using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class AdvanceTerm
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserId { get; set; }

            [Required] public Guid SchoolId { get; set; }
            [Required] public SchoolTerms NewTerm { get; set; }
            [Required] public DateTime NewTermStartDate { get; set; }
            [Required] public DateTime NewTermEndDate { get; set; }
            public DateTime? NextTermBegins { get; set; }

            // ── NEW: same shape as rollover ──
            public List<StreamAssignment> StreamAssignments { get; set; } = new();
        }

        public class StreamAssignment
        {
            public Guid StudentId { get; set; }
            public StreamType Stream { get; set; }
        }

        public class Result : BasicActionResult
        {
            public string Message { get; set; }
            public SchoolTerms? NewTerm { get; set; }
            public SchoolSessions? CurrentSession { get; set; }

            public Result(string error) : base(error) { Message = error; }
            public Result(HttpStatusCode code, string msg) : base(code) { Message = msg; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;
            private readonly IPromotionStreamHelper _promotStreamHelper;

            public Handler(ReadWriteSchoolPilotContext context, IPromotionStreamHelper promotionStreamHelper)
            {
                _context = context;
                _promotStreamHelper = promotionStreamHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var school = await _context.Schools
                    .FirstOrDefaultAsync(s => s.Id == request.SchoolId
                        && s.AccountId == request.AccountId
                        && !s.IsDeprecated, ct);

                if (school == null) return new Result("School not found");
                if (school.CurrentTerm == null) return new Result("School has no current term.");

                if (request.NewTerm <= school.CurrentTerm.Value)
                    return new Result("New term must be later than current term.");

                if (request.NewTermEndDate <= request.NewTermStartDate)
                    return new Result("Term end date must be after start date.");

                // ── Validate + apply stream assignments ─────────────────────
                var students = await _context.Students
                    .Where(s => s.AccountId == request.AccountId
                        && s.SchoolId == school.Id
                        && s.Status == StudentStatus.Active
                        && !s.IsDeprecated)
                    .Include(s => s.StudentClassRoom)
                    .ToListAsync(ct);

                var assignmentByStudent = request.StreamAssignments
                    .GroupBy(a => a.StudentId)
                    .ToDictionary(g => g.Key, g => g.First().Stream);

                var missing = new List<string>();

                foreach (var student in students)
                {
                    if (student.StudentClassRoom == null) continue;

                    bool required = _promotStreamHelper.StreamRequiredAtDestination(
                        school,
                        student.StudentClassRoom.ClassName,
                        request.NewTerm);

                    if (!required) continue;

                    bool hasExisting = student.SeniorClassStream.HasValue;
                    bool hasNew = assignmentByStudent.ContainsKey(student.Id);

                    if (!hasExisting && !hasNew)
                        missing.Add($"{student.FirstName} {student.LastName}".Trim());
                }

                if (missing.Count > 0)
                {
                    var preview = string.Join(", ", missing.Take(5));
                    var suffix = missing.Count > 5 ? $", +{missing.Count - 5} more" : "";
                    return new Result(HttpStatusCode.BadRequest,
                        $"A stream is required for {missing.Count} student(s) entering this term. " +
                        $"Missing for: {preview}{suffix}.");
                }

                foreach (var student in students)
                {
                    if (assignmentByStudent.TryGetValue(student.Id, out var newStream))
                    {
                        if (!Enum.IsDefined(typeof(StreamType), newStream))
                            return new Result($"Invalid stream for {student.FirstName} {student.LastName}.");
                        student.SeniorClassStream = newStream;
                    }
                }

                // ── Advance term ─────────────────────────────────────────────
                var oldTerm = school.CurrentTerm.Value;
                school.CurrentTerm = request.NewTerm;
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
                    ExtraDetails = $"Advanced term {oldTerm} → {request.NewTerm}. " +
                                   $"Streams assigned: {request.StreamAssignments.Count}"
                });

                await _context.SaveChangesAsync(ct);

                return new Result(HttpStatusCode.OK, $"Advanced to {request.NewTerm}")
                {
                    NewTerm = request.NewTerm,
                    CurrentSession = school.CurrentSessions
                };
            }
        }
    }
}