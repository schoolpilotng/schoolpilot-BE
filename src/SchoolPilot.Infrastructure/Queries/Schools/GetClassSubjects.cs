

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetClassSubjects
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid ClassId { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public List<SubjectDto> Subjects { get; set; } = new();

            public Result(string errorMessage) : base(errorMessage) { }

            public Result(HttpStatusCode status, List<SubjectDto> subjects) : base(status)
            {
                Subjects = subjects;
            }
        }

        public class SubjectDto
        {
            public int Value { get; set; }
            public string Name { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var schoolClass = await _context.Classes
                    .FirstOrDefaultAsync(c =>
                        c.Id == request.ClassId &&
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated,
                        cancellationToken);

                if (schoolClass == null)
                    return new Result("Class not found");

                var subjectEnums = await _context.ClassSubjects
                    .Where(cs => cs.ClassRoomId == request.ClassId && cs.AccountId == request.AccountId)
                    .Select(cs => cs.Subject)
                    .ToListAsync(cancellationToken);

                Logger.Info($"Fetched {subjectEnums.Count} subjects for class {schoolClass.ClassName}");

                var subjects = subjectEnums
                    .Select(s => new SubjectDto
                    {
                        Value = (int)s,
                        Name = s.ToString()
                    })
                    .ToList();

                return new Result(HttpStatusCode.OK, subjects);
            }
        }

    }
}
