

using MediatR;
using NodaTime;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Common.Attributes;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Data.Attributes;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Queries.Accounts
{
    public class GetActivityLogs
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            private string _order;

            [JsonIgnore]
            public Guid AccountId { get; set; }

            public int Page { get; set; } = 1;

            public int PageLength { get; set; } = 25;
        }

        public class Result : PagedResult<Model>
        {

        }

        public class Model
        {
            public Guid Id { get; set; }

            public Guid UserId { get; set; }

            [Sortable("UserFirstName")]
            public string UserFirstName { get; set; }

            [Sortable("UserLastName")]
            public string UserLastName { get; set; }

            [Sortable("Category")]
            public string Category { get; set; }

            [Sortable("Summary")]
            public string Summary { get; set; }

            [Sortable("CreatedOn")]
            public DateTime CreatedOn { get; set; }

            [Sortable(("EntityType"))]
            public ActivityEntityType EntityType { get; set; }

            public int ActionId { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            private readonly DateTimeZone _timeZone = DateTimeZoneProviders.Tzdb["Africa/Lagos"];

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Query message, CancellationToken cancellationToken)
            {
                var query = from log in _readContext.ActivityLogs
                            join user in _readContext.Users on log.UserId equals user.Id
                            join userAff in _readContext.UserAffiliations on log.UserId equals userAff.UserId into userAffTable
                            from userAffiliation in userAffTable.DefaultIfEmpty()
                            where log.AccountId == message.AccountId
                                  && userAffiliation.AccountId == message.AccountId
                                  && !userAffiliation.IsDeprecated
                            select new
                            {
                                log,
                                userAffiliation,
                                user
                            };

                var logs = query.Select(x => new Model
                {
                    Id = x.log.Id,
                    UserId = x.log.UserId,
                    UserFirstName = (x.userAffiliation != null) ? x.userAffiliation.FirstName : x.user.FirstName,
                    UserLastName = (x.userAffiliation != null) ? x.userAffiliation.LastName : x.user.LastName,
                    EntityType = x.log.EntityType,
                    ActionId = x.log.ActionId,
                    Summary = x.log.Summary,
                    CreatedOn = x.log.CreatedOn.Value
                });

                var result = await logs.ToPageResultsAsync<Model, Result>(message, 100);

                for (var i = result.Items.Count - 1; i >= 0; i--)
                {
                    var item = result.Items[i];

                    if (item.EntityType.GetAttribute<ActivityEntityType, ActivityLogActionListAttribute>().ActionEnum.GetEnumNames().Length < item.ActionId)
                    {
                        item.Summary = null;
                    }

                    item.Category = item.EntityType.GetDescription();
                    item.CreatedOn = item.CreatedOn.ConvertUtcToLocalTime(_timeZone);
                }

                return result;
            }
        }
    }
}
