//using JetBrains.Annotations;
//using MediatR;
//using Microsoft.EntityFrameworkCore;
//using Newtonsoft.Json;
//using NLog;
//using SchoolPilot.Business.BasicResults;
//using SchoolPilot.Common.Enums;
//using SchoolPilot.Data.Context;
//using SchoolPilot.Data.Entities.Logs;
//using SchoolPilot.Data.Entities.Students;
//using SchoolPilot.Data.Helpers;
//using System.ComponentModel.DataAnnotations;
//using System.Net;

//namespace SchoolPilot.Infrastructure.Commands.School
//{
//    public static class AdvanceSchoolTerm
//    {
//        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

//        public class Request : IRequest<Result>
//        {
//            [JsonIgnore] public Guid AccountId { get; set; }
//            [JsonIgnore] public Guid UserId { get; set; }

//            [Required] public Guid SchoolId { get; set; }

//            [Required] public SchoolTerms NewTerm { get; set; }

//            [Required] public DateTime NewTermStartDate { get; set; }
//            [Required] public DateTime NewTermEndDate { get; set; }

//            public DateTime? NextTermBegins { get; set; }
//        }

//        [UsedImplicitly]
//        public class Result : BasicActionResult
//        {
//            public string Message { get; set; }
//            public Guid SchoolId { get; set; }
//            public SchoolTerms? NewTerm { get; set; }
//            public SchoolSessions? CurrentSession { get; set; }
//            public int StudentsProcessed { get; set; }

//            public Result(string error) : base(error) { Message = error; }

//            public Result(string message, Guid schoolId, SchoolTerms term,
//                SchoolSessions session, int studentsProcessed)
//                : base(HttpStatusCode.OK)
//            {
//                Message = message;
//                SchoolId = schoolId;
//                NewTerm = term;
//                CurrentSession = session;
//                StudentsProcessed = studentsProcessed;
//            }
//        }

//        public class Handler : IRequestHandler<Request, Result>
//        {
//            private readonly ReadWriteSchoolPilotContext _context;

//            public Handler(ReadWriteSchoolPilotContext context) => _context = context;

//            public async Task<Result> Handle(Request request, CancellationToken ct)
//            {
//                var school = await _context.Schools
//                    .FirstOrDefaultAsync(s => s.Id == request.SchoolId
//                        && s.AccountId == request.AccountId
//                        && !s.IsDeprecated, ct);

//                if (school == null)
//                    return new Result("School not found");

//                if (school.CurrentTerm == null || school.CurrentSessions == null)
//                    return new Result("School has no current term/session set");

//                var current = school.CurrentTerm.Value;
//                var expectedNext = current switch
//                {
//                    SchoolTerms.FirstTerm => SchoolTerms.SecondTerm,
//                    SchoolTerms.SecondTerm => SchoolTerms.ThirdTerm,
//                    _ => (SchoolTerms?)null
//                };

//                if (expectedNext == null)
//                    return new Result("Third term is the last term. Use session rollover to advance.");

//                if (request.NewTerm != expectedNext.Value)
//                    return new Result($"Expected next term to be {expectedNext.Value}, got {request.NewTerm}.");

//                if (request.NewTermEndDate <= request.NewTermStartDate)
//                    return new Result("Term end date must be after start date.");

//                var oldTerm = school.CurrentTerm.Value;
//                var currentSession = school.CurrentSessions.Value;
//                var effectiveAt = DateTime.UtcNow;

//                var students = await _context.Students
//                    .Where(s => s.AccountId == request.AccountId
//                        && s.SchoolId == school.Id
//                        && s.Status == StudentStatus.Active
//                        && !s.IsDeprecated)
//                    .Select(s => new { s.Id, s.ClassRoomId })
//                    .ToListAsync(ct);

//                var studentIds = students.Select(s => s.Id).ToList();

//                var openRows = await _context.StudentClassHistories
//                    .Where(h => h.AccountId == request.AccountId
//                        && studentIds.Contains(h.StudentId)
//                        && h.EffectiveTo == null)
//                    .ToListAsync(ct);

//                var openRowByStudent = openRows
//                    .GroupBy(h => h.StudentId)
//                    .ToDictionary(g => g.Key, g => g.First());

//                var newRows = new List<StudentClassHistory>();
//                int processed = 0;

//                foreach (var student in students)
//                {
//                    Guid classRoomId;

//                    if (openRowByStudent.TryGetValue(student.Id, out var openRow))
//                    {
//                        classRoomId = openRow.ClassRoomId;

//                        openRow.EffectiveTo = effectiveAt;
//                        openRow.ExitReason = StudentClassExitReason.ContinuedInSameClass;
//                        openRow.Notes = string.IsNullOrWhiteSpace(openRow.Notes)
//                            ? $"Term advanced from {oldTerm} to {request.NewTerm}"
//                            : openRow.Notes + $" | Term advanced from {oldTerm} to {request.NewTerm}";
//                    }
//                    else
//                    {
//                        classRoomId = student.ClassRoomId;

//                        Logger.Warn(
//                            "AdvanceSchoolTerm: student {StudentId} has no open history row; falling back to ClassRoomId {ClassRoomId}",
//                            student.Id, classRoomId);
//                    }

//                    newRows.Add(new StudentClassHistory
//                    {
//                        Id = SequentialGuid.Create(),
//                        AccountId = request.AccountId,
//                        StudentId = student.Id,
//                        ClassRoomId = classRoomId,
//                        Session = currentSession,
//                        Term = request.NewTerm,
//                        EffectiveFrom = effectiveAt,
//                        EffectiveTo = null,
//                        ExitReason = null,
//                        Notes = "Continued in same class (term advance)",
//                    });

//                    processed++;
//                }

//                if (newRows.Any())
//                    await _context.StudentClassHistories.AddRangeAsync(newRows, ct);

//                school.CurrentTerm = request.NewTerm;
//                school.CurrentTermStartDate = request.NewTermStartDate;
//                school.CurrentTermEndDate = request.NewTermEndDate;
//                school.NextTermBegins = request.NextTermBegins;

//                _context.ActivityLogs.Add(new ActivityLog
//                {
//                    Id = SequentialGuid.Create(),
//                    AccountId = request.AccountId,
//                    UserId = request.UserId,
//                    DomainId = school.Id,
//                    DomainType = ActivityDomainType.School,
//                    EntityId = school.Id,
//                    EntityType = ActivityEntityType.School,
//                    ActionId = (int)ActivityLogSchoolAction.UpdateSchool,
//                    EntityName = school.SchoolName,
//                    ExtraDetails = $"Advanced from {oldTerm} to {request.NewTerm} "
//                                 + $"({request.NewTermStartDate:yyyy-MM-dd} – {request.NewTermEndDate:yyyy-MM-dd}). "
//                                 + $"Students processed: {processed}"
//                });

//                await _context.SaveChangesAsync(ct);

//                Logger.Info($"School {school.Id} advanced from {oldTerm} to {request.NewTerm}. "
//                          + $"Processed {processed} students.");

//                return new Result(
//                    $"Moved to {request.NewTerm}",
//                    school.Id,
//                    request.NewTerm,
//                    currentSession,
//                    processed);
//            }
//        }
//    }
//}