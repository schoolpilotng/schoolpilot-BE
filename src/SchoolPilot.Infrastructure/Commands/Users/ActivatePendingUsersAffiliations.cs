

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
using SchoolPilot.Infrastructure.Attributes;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class ActivatePendingUsersAffiliations
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Command : IRequest<Unit>
        {
            public Guid UserId { get; set; }

            public DateTimeZone TimeZone { get; set; }
        }

        [UsedImplicitly]
        [SkipConcurrentUserActivationsFilter]
        public class Handler : IRequestHandler<Command, Unit>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _readWriteContext = context;
            }

            public async Task<Unit> Handle(Command message, CancellationToken cancellationToken)
            {
                var userAffiliations = await _readWriteContext.UserAffiliations
                    .Where(x => x.UserId == message.UserId && !x.IsDeprecated && x.Status == UserStatus.PendingInvite)
                    .ToListAsync(cancellationToken);

                var user = await _readWriteContext.Users.FirstAsync(f => f.Id == message.UserId);

                foreach (var userAffiliation in userAffiliations)
                {
                    var existingPendingHistory =
                        await _readWriteContext.UserAffiliationsHistories.FirstOrDefaultAsync(x =>
                            x.AccountId == userAffiliation.AccountId && x.UserAffiliationId == userAffiliation.Id && x.EndDate == null && x.Status == UserStatus.PendingInvite);

                    if (existingPendingHistory == null)
                    {
                        continue;
                    }

                    var today = message.TimeZone.GetNow();
                    existingPendingHistory.EndDate = today;
                    var newHistory = new UserAffiliationHistory
                    {
                        AccountId = userAffiliation.AccountId,
                        UserAffiliationId = userAffiliation.Id,
                        Status = UserStatus.Active,
                        StartDate = today,
                        EndDate = null,
                        Comments = "Activate Pending User"
                    };

                    _readWriteContext.UserAffiliationsHistories.Add(newHistory);
                    userAffiliation.Status = UserStatus.Active;
                    userAffiliation.FirstName = user.FirstName;
                    userAffiliation.LastName = user.LastName;
                }

                try
                {
                    await _readWriteContext.SaveChangesAsync();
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
