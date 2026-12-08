using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Classes
{
    public static class GetSubjectsOfferedByClass
    {
        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<SubjectDto> Items { get; set; } = new();

            public Result(List<SubjectDto> items)
            {
                Items = items;
            }

            public Result(string error) : base(error) { }
        }

        public class SubjectDto
        {
            public Guid SubjectId { get; set; }
            public AcademicSubjects Subject { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var classExists = await _context.Classes
                    .AnyAsync(c =>
                        c.Id == request.ClassId &&
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated,
                        cancellationToken);

                if (!classExists)
                    return new Result("Class not found.");

                var subjects = await _context.ClassSubjects
                    .Where(cs =>
                        cs.ClassRoomId == request.ClassId &&
                        cs.AccountId == request.AccountId)
                    .Select(cs => new SubjectDto
                    {
                        SubjectId = cs.Id,
                        Subject = cs.Subject
                    })
                    .Distinct()
                    .OrderBy(x => x.Subject)
                    .ToListAsync(cancellationToken);

                return new Result(subjects);
            }
        }
    }
}
