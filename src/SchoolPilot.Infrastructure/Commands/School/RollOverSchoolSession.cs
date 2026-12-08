using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class RollOverSchoolSession
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserId { get; set; }

            [Required] public Guid SchoolId { get; set; }
            [Required] public SchoolSessions NewSession { get; set; }
            [Required] public DateTime NewTermStartDate { get; set; }
            [Required] public DateTime NewTermEndDate { get; set; }
            public DateTime? NextTermBegins { get; set; }
            public bool PromoteStudents { get; set; } = true;

            // ── NEW: per-student stream assignments for eligible promotions.
            //         Only required for students whose PromotionPreview.StreamRequired
            //         was true in the preview step. Students with existing streams
            //         who are re-submitting their existing choice should also be sent
            //         (or can be omitted — existing value is preserved).
            public List<StreamAssignment> StreamAssignments { get; set; } = new();
        }

        public class StreamAssignment
        {
            public Guid StudentId { get; set; }
            public StreamType Stream { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public string Message { get; set; }
            public int PromotedCount { get; set; }
            public int GraduatedCount { get; set; }
            public int TotalStudents { get; set; }
            public List<PromotionDetail> Promotions { get; set; } = new();

            public Result(string error) : base(error) { Message = error; }

            public Result(string message, int promoted, int graduated, int total,
                List<PromotionDetail> details)
                : base(HttpStatusCode.OK)
            {
                Message = message;
                PromotedCount = promoted;
                GraduatedCount = graduated;
                TotalStudents = total;
                Promotions = details;
            }
        }

        public class PromotionDetail
        {
            public Guid StudentId { get; set; }
            public string StudentName { get; set; }
            public Guid? FromClassId { get; set; }
            public string FromClassName { get; set; }
            public Guid? ToClassId { get; set; }
            public string ToClassName { get; set; }
            public string Outcome { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;
            private readonly IClassPromotionMap _classPromotionMap;
            private readonly IPromotionStreamHelper _promotStreamHelper;

            public Handler(ReadWriteSchoolPilotContext context, IClassPromotionMap classPromotionMap, IPromotionStreamHelper promotStreamHelper)
            {
                _context = context;
                _classPromotionMap = classPromotionMap;
                _promotStreamHelper = promotStreamHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var school = await _context.Schools
                    .FirstOrDefaultAsync(s => s.Id == request.SchoolId
                        && s.AccountId == request.AccountId
                        && !s.IsDeprecated, ct);

                if (school == null)
                    return new Result("School not found");

                if (school.CurrentTerm != SchoolTerms.ThirdTerm)
                    return new Result("Session rollover can only happen at the end of the third term.");

                if (school.CurrentSessions == null)
                    return new Result("School has no current session set.");

                if (request.NewSession <= school.CurrentSessions.Value)
                    return new Result("New session must be later than the current session.");

                if (request.NewTermEndDate <= request.NewTermStartDate)
                    return new Result("Term end date must be after start date.");

                var oldSession = school.CurrentSessions.Value;
                var oldTerm = school.CurrentTerm.Value;
                var effectiveAt = DateTime.UtcNow;

                var promotions = new List<PromotionDetail>();
                int promotedCount = 0;
                int graduatedCount = 0;

                var classes = await _context.Classes
                    .Where(c => c.AccountId == request.AccountId
                        && c.SchoolId == school.Id
                        && !c.IsDeprecated)
                    .Select(c => new { c.Id, c.ClassName })
                    .ToListAsync(ct);

                var nextClassByClassId = _classPromotionMap.Build(classes.Select(c => (c.Id, c.ClassName)));
                var classById = classes.ToDictionary(c => c.Id, c => c.ClassName);

                var students = await _context.Students
                    .Where(s => s.AccountId == request.AccountId
                        && s.SchoolId == school.Id
                        && s.Status == StudentStatus.Active
                        && !s.IsDeprecated)
                    .ToListAsync(ct);

                if (request.PromoteStudents)
                {
                    var unmappedCount = students.Count(s => !nextClassByClassId.ContainsKey(s.ClassRoomId));
                    if (unmappedCount > 0)
                    {
                        return new Result(
                            $"{unmappedCount} active student(s) are in a class that is missing, deprecated or not a standard class. " +
                            "Their promotion can't be determined. Run the rollover preview and fix them before rolling over.");
                    }
                }

                // ── NEW: validate stream assignments ─────────────────────────
                var assignmentByStudent = request.StreamAssignments
                    .GroupBy(a => a.StudentId)
                    .ToDictionary(g => g.Key, g => g.First().Stream);

                var missingStreams = new List<string>();

                if (request.PromoteStudents)
                {
                    foreach (var student in students)
                    {
                        if (!nextClassByClassId.TryGetValue(student.ClassRoomId, out var toClassId)) continue;
                        if (!toClassId.HasValue) continue; // graduate — no stream pick

                        var toClassName = classById.TryGetValue(toClassId.Value, out var name) ? name : null;
                        if (toClassName == null) continue;

                        bool streamRequired = _promotStreamHelper.StreamRequiredAtDestination(
                            school,
                            toClassName,
                            SchoolTerms.FirstTerm);

                        if (!streamRequired) continue;

                        // If already has a stream AND no new assignment given,
                        // that's fine — keep the existing one.
                        bool hasExisting = student.SeniorClassStream.HasValue;
                        bool hasNew = assignmentByStudent.ContainsKey(student.Id);

                        if (!hasExisting && !hasNew)
                        {
                            missingStreams.Add($"{student.FirstName} {student.LastName}".Trim());
                        }
                    }
                }

                if (missingStreams.Count > 0)
                {
                    var preview = string.Join(", ", missingStreams.Take(5));
                    var suffix = missingStreams.Count > 5 ? $", +{missingStreams.Count - 5} more" : "";
                    return new Result(
                        $"A stream is required for {missingStreams.Count} student(s) entering SSS1 this session. " +
                        $"Missing for: {preview}{suffix}.");
                }

                // ── Apply stream assignments ─────────────────────────────────
                foreach (var student in students)
                {
                    if (assignmentByStudent.TryGetValue(student.Id, out var newStream))
                    {
                        if (!Enum.IsDefined(typeof(StreamType), newStream))
                            return new Result($"Invalid stream for {student.FirstName} {student.LastName}.");
                        student.SeniorClassStream = newStream;
                    }
                }

                // ── Existing rollover logic ──────────────────────────────────
                var studentIds = students.Select(s => s.Id).ToList();

                var openHistoryRows = await _context.StudentClassHistories
                    .Where(h => h.AccountId == request.AccountId
                        && studentIds.Contains(h.StudentId)
                        && h.EffectiveTo == null)
                    .ToListAsync(ct);

                var openHistoryByStudent = openHistoryRows
                    .GroupBy(h => h.StudentId)
                    .ToDictionary(g => g.Key, g => g.First());

                var newHistoryRows = new List<StudentClassHistory>();

                foreach (var student in students)
                {
                    var fromClassId = student.ClassRoomId;
                    nextClassByClassId.TryGetValue(fromClassId, out var toClassId);

                    var fromClassName = classById.TryGetValue(fromClassId, out var fromName) ? fromName : "(unknown)";
                    var toClassName = toClassId.HasValue && classById.TryGetValue(toClassId.Value, out var toName) ? toName : null;

                    if (openHistoryByStudent.TryGetValue(student.Id, out var openRow))
                    {
                        openRow.EffectiveTo = effectiveAt;
                        openRow.ExitReason = toClassId.HasValue
                            ? StudentClassExitReason.Promoted
                            : StudentClassExitReason.Graduated;

                        var endNote = $"Ended {oldSession} {oldTerm}";
                        openRow.Notes = string.IsNullOrWhiteSpace(openRow.Notes) ? endNote : openRow.Notes + " | " + endNote;
                    }
                    else
                    {
                        var backfill = new StudentClassHistory
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            StudentId = student.Id,
                            ClassRoomId = fromClassId,
                            Session = oldSession,
                            Term = oldTerm,
                            EffectiveFrom = student.CreatedOn ?? effectiveAt,
                            EffectiveTo = effectiveAt,
                            ExitReason = toClassId.HasValue ? StudentClassExitReason.Promoted : StudentClassExitReason.Graduated,
                            Notes = "Backfilled during rollover",
                        };
                        _context.StudentClassHistories.Add(backfill);
                    }

                    if (request.PromoteStudents)
                    {
                        if (toClassId.HasValue)
                        {
                            student.ClassRoomId = toClassId.Value;

                            newHistoryRows.Add(new StudentClassHistory
                            {
                                Id = SequentialGuid.Create(),
                                AccountId = request.AccountId,
                                StudentId = student.Id,
                                ClassRoomId = toClassId.Value,
                                Session = request.NewSession,
                                Term = SchoolTerms.FirstTerm,
                                EffectiveFrom = effectiveAt,
                                EffectiveTo = null,
                                ExitReason = null,
                                Notes = $"Promoted from {fromClassName}",
                            });

                            promotedCount++;
                            promotions.Add(new PromotionDetail
                            {
                                StudentId = student.Id,
                                StudentName = $"{student.FirstName} {student.LastName}".Trim(),
                                FromClassId = fromClassId,
                                FromClassName = fromClassName,
                                ToClassId = toClassId.Value,
                                ToClassName = toClassName!,
                                Outcome = "Promoted"
                            });
                        }
                        else
                        {
                            student.Status = StudentStatus.Graduated;
                            graduatedCount++;
                            promotions.Add(new PromotionDetail
                            {
                                StudentId = student.Id,
                                StudentName = $"{student.FirstName} {student.LastName}".Trim(),
                                FromClassId = fromClassId,
                                FromClassName = fromClassName,
                                ToClassId = null,
                                ToClassName = "",
                                Outcome = "Graduated"
                            });
                        }
                    }
                    else
                    {
                        newHistoryRows.Add(new StudentClassHistory
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            StudentId = student.Id,
                            ClassRoomId = fromClassId,
                            Session = request.NewSession,
                            Term = SchoolTerms.FirstTerm,
                            EffectiveFrom = effectiveAt,
                            EffectiveTo = null,
                            ExitReason = null,
                            Notes = "Continued in same class (promotion skipped)",
                        });
                    }
                }

                if (newHistoryRows.Any())
                    await _context.StudentClassHistories.AddRangeAsync(newHistoryRows, ct);

                school.CurrentSessions = request.NewSession;
                school.CurrentTerm = SchoolTerms.FirstTerm;
                school.CurrentTermStartDate = request.NewTermStartDate;
                school.CurrentTermEndDate = request.NewTermEndDate;
                school.NextTermBegins = request.NextTermBegins;

                _context.ActivityLogs.Add(new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = school.Id,
                    DomainType = ActivityDomainType.School,
                    EntityId = school.Id,
                    EntityType = ActivityEntityType.School,
                    ActionId = (int)ActivityLogSchoolAction.UpdateSchool,
                    EntityName = school.SchoolName,
                    ExtraDetails = $"Rolled over from {oldSession} {oldTerm} to {request.NewSession} {SchoolTerms.FirstTerm}. " +
                                   $"Promoted: {promotedCount}, Graduated: {graduatedCount}, Streams assigned: {request.StreamAssignments.Count}"
                });

                await _context.SaveChangesAsync(ct);

                Logger.Info($"School {school.Id} rolled over from {oldSession} {oldTerm} to {request.NewSession} {SchoolTerms.FirstTerm}");

                return new Result(
                    $"Rolled over to {request.NewSession} {SchoolTerms.FirstTerm}",
                    promotedCount,
                    graduatedCount,
                    students.Count,
                    promotions);
            }
        }
    }
}