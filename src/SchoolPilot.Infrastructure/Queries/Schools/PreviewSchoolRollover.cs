using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Infrastructure.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.School
{
    public static class PreviewSchoolRollover
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserId { get; set; }

            public Guid SchoolId { get; set; }
            public SchoolSessions NewSession { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Guid SchoolId { get; set; }
            public SchoolSessions? CurrentSession { get; set; }
            public SchoolTerms? CurrentTerm { get; set; }
            public SchoolSessions? NewSession { get; set; }
            public int TotalStudents { get; set; }
            public int PromotedCount { get; set; }
            public int GraduatedCount { get; set; }
            public int ReviewCount { get; set; }
            public int StreamSelectionRequiredCount { get; set; }  // NEW
            public List<PromotionPreview> Promotions { get; set; } = new();
            public string? Error { get; set; }

            public Result(string error) : base(error) { Error = error; }
            public Result() : base(HttpStatusCode.OK) { }
        }

        public class PromotionPreview
        {
            public Guid StudentId { get; set; }
            public string StudentName { get; set; }
            public Guid? FromClassId { get; set; }
            public string FromClassName { get; set; }
            public Guid? ToClassId { get; set; }
            public string ToClassName { get; set; }
            public string Outcome { get; set; }

            // ── NEW: stream info for the promotion UI ──
            /// <summary>
            /// True if the school's config requires this student to have a
            /// stream at the DESTINATION (class, term).
            /// </summary>
            public bool StreamRequired { get; set; }

            /// <summary>
            /// The student's current stream, if any. FE preselects this
            /// in the dropdown when StreamRequired = true.
            /// </summary>
            public StreamType? CurrentStream { get; set; }

            /// <summary>
            /// Streams the FE should offer in the dropdown (typically all 3
            /// for senior promotions; empty for non-senior).
            /// </summary>
            public List<StreamType> ApplicableStreams { get; set; } = new();
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private const string PromotedOutcome = "Promoted";
            private const string GraduatedOutcome = "Graduated";
            private const string NeedsReviewOutcome = "Needs review";

            private readonly ReadSchoolPilotContext _readContext;

            private readonly IPromotionStreamHelper _promotStreamHelper;

            public Handler(ReadSchoolPilotContext readContext, IPromotionStreamHelper promotionStreamHelper)
            {
                _readContext = readContext;
                _promotStreamHelper = promotionStreamHelper;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s => s.Id == request.SchoolId
                        && s.AccountId == request.AccountId
                        && !s.IsDeprecated, ct);

                if (school == null)
                    return new Result("School not found");

                if (school.CurrentTerm != SchoolTerms.ThirdTerm)
                    return new Result("Session rollover is only available at the end of the third term.");

                if (school.CurrentSessions == null)
                    return new Result("School has no current session set.");

                if (request.NewSession <= school.CurrentSessions.Value)
                    return new Result("New session must be later than the current session.");

                var classes = await _readContext.Classes
                    .Where(c => c.AccountId == request.AccountId
                        && c.SchoolId == school.Id
                        && !c.IsDeprecated)
                    .Select(c => new { c.Id, c.ClassName })
                    .ToListAsync(ct);

                var orderByClassName = Enum.GetValues<SchoolClassRooms>()
                    .ToDictionary(v => v.GetEnumDescription().Trim(), v => (int)v, StringComparer.OrdinalIgnoreCase);

                var orderedClasses = classes
                    .Where(c => !string.IsNullOrWhiteSpace(c.ClassName)
                        && orderByClassName.ContainsKey(c.ClassName.Trim()))
                    .Select(c => new { c.Id, c.ClassName, Order = orderByClassName[c.ClassName.Trim()] })
                    .OrderBy(c => c.Order)
                    .ToList();

                var nextClassByClassId = new Dictionary<Guid, Guid?>();
                for (int i = 0; i < orderedClasses.Count; i++)
                {
                    nextClassByClassId[orderedClasses[i].Id] =
                        i + 1 < orderedClasses.Count ? orderedClasses[i + 1].Id : (Guid?)null;
                }

                var classById = classes.ToDictionary(c => c.Id, c => c.ClassName);

                var students = await _readContext.Students
                    .Where(s => s.AccountId == request.AccountId
                        && s.SchoolId == school.Id
                        && s.Status == StudentStatus.Active
                        && !s.IsDeprecated)
                    .Select(s => new
                    {
                        s.Id,
                        s.FirstName,
                        s.LastName,
                        s.ClassRoomId,
                        s.SeniorClassStream
                    })
                    .ToListAsync(ct);

                var promotions = new List<PromotionPreview>();
                int streamRequiredCount = 0;

                foreach (var student in students)
                {
                    var hasPath = nextClassByClassId.TryGetValue(student.ClassRoomId, out var toClassId);

                    var fromClassName = classById.TryGetValue(student.ClassRoomId, out var fromName)
                        ? fromName
                        : "(unknown)";

                    var toClassName = toClassId.HasValue && classById.TryGetValue(toClassId.Value, out var toName)
                        ? toName
                        : null;

                    var outcome = !hasPath
                        ? NeedsReviewOutcome
                        : toClassId.HasValue ? PromotedOutcome : GraduatedOutcome;

                    // ── Compute stream requirement at the DESTINATION ──
                    // Rollover always lands at (destination class, FirstTerm) in the new session.
                    bool streamRequired = false;
                    var applicableStreams = new List<StreamType>();

                    if (outcome == PromotedOutcome && toClassName != null)
                    {
                        streamRequired = _promotStreamHelper.StreamRequiredAtDestination(
                            school,
                            toClassName,
                            SchoolTerms.FirstTerm);

                        if (streamRequired)
                        {
                            applicableStreams = new List<StreamType>
                            {
                                StreamType.Science,
                                StreamType.Arts,
                                StreamType.Commercial
                            };
                            streamRequiredCount++;
                        }
                    }

                    promotions.Add(new PromotionPreview
                    {
                        StudentId = student.Id,
                        StudentName = $"{student.FirstName} {student.LastName}".Trim(),
                        FromClassId = student.ClassRoomId,
                        FromClassName = fromClassName,
                        ToClassId = toClassId,
                        ToClassName = toClassName ?? "",
                        Outcome = outcome,
                        StreamRequired = streamRequired,
                        CurrentStream = streamRequired ? student.SeniorClassStream : null,
                        ApplicableStreams = applicableStreams
                    });
                }

                return new Result
                {
                    SchoolId = school.Id,
                    CurrentSession = school.CurrentSessions,
                    CurrentTerm = school.CurrentTerm,
                    NewSession = request.NewSession,
                    TotalStudents = students.Count,
                    PromotedCount = promotions.Count(p => p.Outcome == PromotedOutcome),
                    GraduatedCount = promotions.Count(p => p.Outcome == GraduatedOutcome),
                    ReviewCount = promotions.Count(p => p.Outcome == NeedsReviewOutcome),
                    StreamSelectionRequiredCount = streamRequiredCount,
                    Promotions = promotions.OrderBy(p => p.Outcome).ThenBy(p => p.StudentName).ToList()
                };
            }
        }
    }
}