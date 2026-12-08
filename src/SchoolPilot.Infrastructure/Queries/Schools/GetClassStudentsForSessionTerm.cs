using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetClassStudentsForSessionTerm
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<StudentListItemDto> Students { get; set; } = new();

            public Result() : base(HttpStatusCode.OK) { }
            public Result(string error) : base(error) { }
        }

        public class StudentListItemDto
        {
            public Guid StudentId { get; set; }
            public string Name { get; set; } = "";
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                // Same historical roster logic as the broadsheet handler.
                var studentIdsInClass = await ClassRosterHelper.GetStudentIdsInClassAsync(
                    _readContext,
                    request.AccountId,
                    request.ClassId,
                    request.SchoolSession,
                    request.SchoolTerm,
                    ct);

                if (!studentIdsInClass.Any())
                    return new Result("No students found in this class for the given session/term.");

                var students = await _readContext.Students
                    .Where(s => studentIdsInClass.Contains(s.Id) && !s.IsDeprecated)
                    .Select(s => new StudentListItemDto
                    {
                        StudentId = s.Id,
                        Name = s.LastName + " " + s.FirstName
                    })
                    .OrderBy(s => s.Name)
                    .ToListAsync(ct);

                if (!students.Any())
                    return new Result("No students found in this class.");

                return new Result
                {
                    Students = students
                };
            }
        }
    }
}