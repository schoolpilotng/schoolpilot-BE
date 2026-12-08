using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class BackfillStudentClassHistories
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }

            public Guid? SchoolId { get; set; }

            public bool DryRun { get; set; } = true;
        }

        public class Result : BasicActionResult
        {
            public int StudentsScanned { get; set; }
            public int StudentsToBackfill { get; set; }
            public int StudentsBackfilled { get; set; }
            public int StudentsSkippedAlreadyHaveHistory { get; set; }
            public int StudentsSkippedNoActiveSchoolSession { get; set; }
            public string Message { get; set; }
            public List<BackfillPreview> Preview { get; set; } = new();
            public List<string> Errors { get; set; } = new();

            public Result(string error) : base(error)
            {
                Message = error;
            }

            public Result() : base(HttpStatusCode.OK) { }
        }

        public class BackfillPreview
        {
            public Guid StudentId { get; set; }
            public string StudentName { get; set; }
            public Guid ClassRoomId { get; set; }
            public Guid SchoolId { get; set; }
            public SchoolSessions? Session { get; set; }
            public SchoolTerms? Term { get; set; }
            public string Action { get; set; }      
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var result = new Result();

                var studentsQuery = _context.Students
                    .Where(s => s.AccountId == request.AccountId && !s.IsDeprecated);

                if (request.SchoolId.HasValue)
                {
                    studentsQuery = studentsQuery.Where(s => s.SchoolId == request.SchoolId.Value);
                }

                var students = await studentsQuery
                    .Select(s => new
                    {
                        s.Id,
                        s.FirstName,
                        s.LastName,
                        s.ClassRoomId,
                        s.SchoolId,
                        s.AccountId,
                        s.CreatedOn
                    })
                    .ToListAsync(ct);

                result.StudentsScanned = students.Count;

                if (!students.Any())
                {
                    result.Message = "No students to process.";
                    return result;
                }

                var schoolIds = students.Select(s => s.SchoolId).Distinct().ToList();

                var schools = await _context.Schools
                    .Where(s => s.AccountId == request.AccountId
                        && schoolIds.Contains(s.Id))
                    .Select(s => new
                    {
                        s.Id,
                        s.SchoolName,
                        s.CurrentSessions,
                        s.CurrentTerm
                    })
                    .ToListAsync(ct);

                var schoolsById = schools.ToDictionary(s => s.Id);

                var studentIds = students.Select(s => s.Id).ToList();

                var studentsWithHistory = await _context.StudentClassHistories
                    .Where(h => h.AccountId == request.AccountId
                        && studentIds.Contains(h.StudentId))
                    .Select(h => h.StudentId)
                    .Distinct()
                    .ToListAsync(ct);

                var alreadyHasHistorySet = new HashSet<Guid>(studentsWithHistory);

                var toInsert = new List<StudentClassHistory>();
                var now = DateTime.UtcNow;

                foreach (var student in students)
                {
                    var studentName = $"{student.FirstName} {student.LastName}".Trim();

                    if (alreadyHasHistorySet.Contains(student.Id))
                    {
                        result.StudentsSkippedAlreadyHaveHistory++;
                        result.Preview.Add(new BackfillPreview
                        {
                            StudentId = student.Id,
                            StudentName = studentName,
                            ClassRoomId = student.ClassRoomId,
                            SchoolId = student.SchoolId,
                            Action = "Skipped: already has history"
                        });
                        continue;
                    }

                    if (!schoolsById.TryGetValue(student.SchoolId, out var school))
                    {
                        result.StudentsSkippedNoActiveSchoolSession++;
                        result.Preview.Add(new BackfillPreview
                        {
                            StudentId = student.Id,
                            StudentName = studentName,
                            ClassRoomId = student.ClassRoomId,
                            SchoolId = student.SchoolId,
                            Action = "Skipped: school not found"
                        });
                        continue;
                    }

                    if (school.CurrentSessions == null || school.CurrentTerm == null)
                    {
                        result.StudentsSkippedNoActiveSchoolSession++;
                        result.Preview.Add(new BackfillPreview
                        {
                            StudentId = student.Id,
                            StudentName = studentName,
                            ClassRoomId = student.ClassRoomId,
                            SchoolId = student.SchoolId,
                            Action = "Skipped: school has no current session/term"
                        });
                        continue;
                    }

                    toInsert.Add(new StudentClassHistory
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = student.AccountId,
                        StudentId = student.Id,
                        ClassRoomId = student.ClassRoomId,
                        Session = school.CurrentSessions,
                        Term = school.CurrentTerm,
                        EffectiveFrom = student.CreatedOn ?? now,
                        EffectiveTo = null,
                        ExitReason = null,
                        Notes = "Backfill: initial enrolment",
                    });

                    result.Preview.Add(new BackfillPreview
                    {
                        StudentId = student.Id,
                        StudentName = studentName,
                        ClassRoomId = student.ClassRoomId,
                        SchoolId = student.SchoolId,
                        Session = school.CurrentSessions,
                        Term = school.CurrentTerm,
                        Action = "Will insert"
                    });
                }

                result.StudentsToBackfill = toInsert.Count;

                if (request.DryRun)
                {
                    result.Message = $"DRY RUN: Would insert {toInsert.Count} rows. "
                                   + $"Skipped {result.StudentsSkippedAlreadyHaveHistory} (already have history), "
                                   + $"{result.StudentsSkippedNoActiveSchoolSession} (school session/term missing). "
                                   + $"Set DryRun = false to actually insert.";

                    Logger.Info(result.Message);
                    return result;
                }

                if (!toInsert.Any())
                {
                    result.Message = "Nothing to insert — all students already have history.";
                    return result;
                }

                try
                {
                    await _context.StudentClassHistories.AddRangeAsync(toInsert, ct);

                    _context.ActivityLogs.Add(new ActivityLog
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = request.AccountId,
                        UserId = Guid.Empty,     
                        DomainId = request.AccountId,
                        DomainType = ActivityDomainType.School,
                        EntityId = request.AccountId,
                        EntityType = ActivityEntityType.School,
                        ActionId = (int)ActivityLogSchoolAction.UpdateSchool,
                        EntityName = "StudentClassHistories Backfill",
                        ExtraDetails = $"Backfilled {toInsert.Count} student class history rows "
                                     + $"(SchoolId filter: {request.SchoolId?.ToString() ?? "all"})."
                    });

                    var saved = await _context.SaveChangesAsync(ct);

                    result.StudentsBackfilled = toInsert.Count;
                    result.Message = $"Backfill complete. Inserted {toInsert.Count} rows.";

                    Logger.Info(result.Message);
                    return result;
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Backfill failed");

                    var inner = ex.InnerException?.Message ?? ex.Message;
                    result.Errors.Add(inner);
                    result.Message = $"Backfill failed: {inner}";
                    return result;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Backfill failed unexpectedly");

                    result.Errors.Add(ex.Message);
                    result.Message = $"Backfill failed: {ex.Message}";
                    return result;
                }
            }
        }
    }
}