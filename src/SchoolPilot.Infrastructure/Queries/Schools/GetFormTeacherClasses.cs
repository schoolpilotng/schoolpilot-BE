using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.School
{
    public static class GetFormTeacherClasses
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Query : IRequest<Result>
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserAffiliationId { get; set; }
        }

        [UsedImplicitly]
        public class ClassSummary
        {
            public Guid ClassId { get; set; }
            public string ClassName { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<ClassSummary> Classes { get; set; } = new();

            public Result() : base(HttpStatusCode.OK) { }
            public Result(string errorMessage) : base(errorMessage) { }
            public Result(HttpStatusCode status) : base(status) { }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Query request, CancellationToken cancellationToken)
            {
                // 1. Load affiliation + its roles
                var affiliation = await _readContext.UserAffiliations
                    .Where(a => a.Id == request.UserAffiliationId
                             && a.AccountId == request.AccountId
                             && !a.IsDeprecated)
                    .Select(a => new
                    {
                        a.Id,
                        userId = a.UserId,
                        Roles = a.Roles.Select(r => r.Role).ToList(),
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (affiliation == null)
                {
                    Logger.Warn(
                        "GetFormTeacherClasses: affiliation {AffiliationId} not found for account {AccountId}.",
                        request.UserAffiliationId, request.AccountId);
                    return new Result("User affiliation not found.");
                }

                // 2. Admin → all non-deprecated classes in the account
                if (affiliation.Roles.Contains(UserRole.Admin))
                {
                    var allClasses = await _readContext.Classes
                        .Where(c => c.AccountId == request.AccountId && !c.IsDeprecated)
                        .OrderBy(c => c.ClassName)
                        .Select(c => new ClassSummary
                        {
                            ClassId = c.Id,
                            ClassName = c.ClassName,
                        })
                        .ToListAsync(cancellationToken);

                    return new Result { Classes = allClasses };
                }

                // 3. Teacher → only classes where they're the form teacher
                if (affiliation.Roles.Contains(UserRole.Teacher))
                {
                    var teacherClasses = await _readContext.Classes
                        .Where(c => c.AccountId == request.AccountId
                                 && c.UserAffiliationId == affiliation.userId
                                 && !c.IsDeprecated)
                        .OrderBy(c => c.ClassName)
                        .Select(c => new ClassSummary
                        {
                            ClassId = c.Id,
                            ClassName = c.ClassName,
                        })
                        .ToListAsync(cancellationToken);

                    return new Result { Classes = teacherClasses };
                }

                // 4. Anyone else
                return new Result("Only admins and teachers can access classes.");
            }
        }
    }
}