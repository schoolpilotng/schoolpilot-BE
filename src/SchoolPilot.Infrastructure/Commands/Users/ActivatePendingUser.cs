

using Hangfire;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using NodaTime;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Data.Extensions;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class ActivatePendingUser
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private static object _lock = new object();

        public class Command : IRequest<Unit>
        {
            public Guid AccountId { get; set; }

            public Guid UserId { get; set; }

            public DateTimeZone TimeZone { get; set; }
        }

        [UsedImplicitly]
        [DisableConcurrentExecution(10000)]
        public class Handler : IRequestHandler<Command, Unit>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _readWriteContext = context;
            }

            public async Task<Unit> Handle(Command message, CancellationToken cancellationToken)
            {
                var userAffiliation = await _readWriteContext.UserAffiliations
                    .Where(x => x.AccountId == message.AccountId && x.UserId == message.UserId && !x.IsDeprecated && x.Status == UserStatus.PendingInvite)
                    .FirstOrDefaultAsync(cancellationToken);

                if (userAffiliation == null)
                {
                    return Unit.Value;
                }

                var existingPendingHistory =
                    await _readWriteContext.UserAffiliationsHistories.FirstOrDefaultAsync(x => x.AccountId == message.AccountId && x.UserAffiliationId == userAffiliation.Id && x.EndDate == null && x.Status == UserStatus.PendingInvite);

                if (existingPendingHistory == null)
                {
                    return Unit.Value;
                }
                var today = message.TimeZone.GetNow();
                existingPendingHistory.EndDate = today;
                var newHistory = new UserAffiliationHistory
                {
                    AccountId = message.AccountId,
                    UserAffiliationId = userAffiliation.Id,
                    Status = UserStatus.Active,
                    StartDate = today,
                    EndDate = null,
                    Comments = "Activate Pending User"
                };

                _readWriteContext.UserAffiliationsHistories.Add(newHistory);
                var user = await _readWriteContext.Users.FirstAsync(f => f.Id == message.UserId);
                userAffiliation.Status = UserStatus.Active;
                userAffiliation.FirstName = user.FirstName;
                userAffiliation.LastName = user.LastName;

                try
                {
                    await _readWriteContext.SaveChangesAsync(cancellationToken);
                }
                catch (DbEntityValidationException e)
                {
                    Logger.Error(e, e.Format());
                }
                return Unit.Value;
            }
        }
    }
}
