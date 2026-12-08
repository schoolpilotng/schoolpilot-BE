

using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Classes
{
    public static class GetClassesWhereTeacherIsFormTeacher
    {
        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid UserId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<ClassDto> Items { get; set; } = new();

            public Result(List<ClassDto> items)
            {
                Items = items;
            }

            public Result(string error) : base(error) { }
        }

        public class ClassDto
        {
            public Guid ClassId { get; set; }
            public string? ClassName { get; set; }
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
                var teacherAffiliationId = await _context.UserAffiliations
                    .Where(x =>
                        x.UserId == request.UserId &&
                        x.AccountId == request.AccountId &&
                        !x.IsDeprecated)
                    .Select(x => x.UserId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (teacherAffiliationId == Guid.Empty)
                {
                    return new Result("Teacher affiliation not found.");
                }

                var classes = await _context.Classes
                    .Where(c =>
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated &&
                        c.UserAffiliationId == teacherAffiliationId)
                    .Select(c => new ClassDto
                    {
                        ClassId = c.Id,
                        ClassName = c.ClassName
                    })
                    .OrderBy(c => c.ClassName)
                    .ToListAsync(cancellationToken);

                return new Result(classes);
            }
        }
    }
}
