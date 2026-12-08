using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetClasses
    {
        public class Query : IRequest<List<Result>>
        {
            [JsonIgnore]
            public Guid? AccountId { get; set; }

            [JsonIgnore]
            public Guid? UserId { get; set; }
        }

        public class Result
        {
            public Guid Id { get; set; }

            public string ClassName { get; set; }

            public SchoolLevel ClassLevel { get; set; }

            public string? FormTeacher { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, List<Result>>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<List<Result>> Handle(Query message, CancellationToken cancellationToken)
            {
                var result = await (from schClass in _readContext.Classes
                                    join userAff in _readContext.UserAffiliations on schClass.UserAffiliationId equals userAff.UserId
                                    into userAffGroup from userAff in userAffGroup.DefaultIfEmpty()
                                    where schClass.AccountId == message.AccountId
                                    && !schClass.IsDeprecated
                                     && (userAff == null || !userAff.IsDeprecated)
                                    select new Result
                                    {
                                        Id = schClass.Id,
                                        ClassName = schClass.ClassName,
                                        ClassLevel = schClass.ClassLevel,
                                        FormTeacher = userAff != null
                                            ? $"{userAff.LastName}, {userAff.FirstName}"
                                            : null
                                    }).ToListAsync(cancellationToken);

                return result;
            }
        }
    }
}
