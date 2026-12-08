using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetSchoolDetails
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid? AccountId { get; set; }

            [JsonIgnore]
            public Guid? UserId { get; set; }
        }

        public class Result
        {
            public Guid Id { get; set; }

            public string SchoolName { get; set; }

            public SchoolSessions? CurrentSession { get; set; }

            public SchoolTerms? CurrentTerm { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Query message, CancellationToken cancellationToken)
            {

                var result = await (from school in _readContext.Schools
                                    where school.AccountId == message.AccountId
                                    && !school.IsDeprecated
                                    select new Result
                                    {
                                        Id = school.Id,
                                        SchoolName = school.SchoolName,
                                        CurrentSession = school.CurrentSessions,
                                        CurrentTerm = school.CurrentTerm,
                                    }).FirstOrDefaultAsync(cancellationToken);

                if(result == null)
                {
                    return new Result();
                }

                return result;
            }
        }
    }
}
