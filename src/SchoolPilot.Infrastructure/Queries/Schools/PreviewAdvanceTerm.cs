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
    public static class PreviewAdvanceTerm
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserId { get; set; }

            public Guid SchoolId { get; set; }
            public SchoolTerms NewTerm { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Guid SchoolId { get; set; }
            public SchoolSessions? CurrentSession { get; set; }
            public SchoolTerms? CurrentTerm { get; set; }
            public SchoolTerms? NewTerm { get; set; }
            public int StreamSelectionRequiredCount { get; set; }
            public List<StudentStreamPreview> Students { get; set; } = new();
            public string? Error { get; set; }

            public Result(string error) : base(error) { Error = error; }
            public Result() : base(HttpStatusCode.OK) { }
        }

        public class StudentStreamPreview
        {
            public Guid StudentId { get; set; }
            public string StudentName { get; set; } = "";
            public string ClassName { get; set; } = "";
            public StreamType? CurrentStream { get; set; }
            public List<StreamType> ApplicableStreams { get; set; } = new();
        }

        public class Handler : IRequestHandler<Query, Result>
        {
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

                if (school == null) return new Result("School not found");

                if (school.CurrentSessions == null)
                    return new Result("School has no current session set.");

                if (request.NewTerm <= school.CurrentTerm)
                    return new Result("New term must be later than the current term.");

                // Load active senior students whose DESTINATION term crosses the threshold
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
                        s.SeniorClassStream,
                        ClassName = s.StudentClassRoom != null ? s.StudentClassRoom.ClassName : null
                    })
                    .ToListAsync(ct);

                var result = new List<StudentStreamPreview>();

                foreach (var student in students)
                {
                    if (student.ClassName == null) continue;

                    bool required = _promotStreamHelper.StreamRequiredAtDestination(
                        school,
                        student.ClassName,
                        request.NewTerm);

                    if (!required) continue;

                    result.Add(new StudentStreamPreview
                    {
                        StudentId = student.Id,
                        StudentName = $"{student.FirstName} {student.LastName}".Trim(),
                        ClassName = student.ClassName,
                        CurrentStream = student.SeniorClassStream,
                        ApplicableStreams = new List<StreamType>
                        {
                            StreamType.Science,
                            StreamType.Arts,
                            StreamType.Commercial
                        }
                    });
                }

                return new Result
                {
                    SchoolId = school.Id,
                    CurrentSession = school.CurrentSessions,
                    CurrentTerm = school.CurrentTerm,
                    NewTerm = request.NewTerm,
                    StreamSelectionRequiredCount = result.Count,
                    Students = result.OrderBy(s => s.StudentName).ToList()
                };
            }
        }
    }
}