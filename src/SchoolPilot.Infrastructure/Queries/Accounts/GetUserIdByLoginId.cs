using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Context;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolPilot.Infrastructure.Queries.Accounts
{
    public static class GetUserIdByLoginId
    {
        public class Query : IRequest<Result>
        {
            public Guid LoginId { get; set; }
        }

        [UsedImplicitly]
        public class Result
        {
            public Guid Id { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext context)
            {
                _readContext = context;
            }

            public async Task<Result> Handle(Query message, CancellationToken cancellationToken)
            {
                var userId = await _readContext.Users
                    .Where(x => x.LoginId == message.LoginId)
                    .Select(x => x.Id)
                    .SingleOrDefaultAsync();

                return new Result
                {
                    Id = userId
                };
            }
        }
    }
}
