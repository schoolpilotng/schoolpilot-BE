

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Infrastructure.Queries.Accounts
{
    public static class GetActivityLogDetails
    {
        public class Query : IRequest<List<DetailModel>>
        {
            public Guid AccountId { get; set; }

            [Required]
            public Guid? ActivityLogId { get; set; }
        }

        public class DetailModel
        {
            public string FieldName { get; set; }

            public string OldValue { get; set; }

            public string NewValue { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<DetailModel>>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<List<DetailModel>> Handle(Query message, CancellationToken cancellationToken)
            {
                var activityLog = await (from log in _readContext.ActivityLogs
                                         where log.AccountId == message.AccountId
                                               && log.Id == message.ActivityLogId
                                         select log).FirstOrDefaultAsync();

                var result = new List<DetailModel>();

                if (activityLog != null)
                {
                    var isCreateLog = activityLog.Summary.Contains("-Create");
                    if (isCreateLog)
                    {
                        var createDetailModel = new DetailModel()
                        {
                            NewValue = activityLog.EntityName,
                            OldValue = string.Empty,
                            FieldName = "Created " + activityLog.EntityType.GetDescription()
                        };
                        result.Add(createDetailModel);
                    }
                    else
                    {
                        var details = await (from detail in _readContext.ActivityLogDetails
                                             where detail.AccountId == message.AccountId
                                                   && detail.ActivityLogId == message.ActivityLogId
                                                   && !(detail.OldValue == null && detail.NewValue == null)
                                             select detail).ToListAsync();

                        var parentIds = details.Select(x => x.ParentId).ToHashSet();

                        result = details.Where(x => !parentIds.Contains(x.Id) && !(x.OldValue != null && x.NewValue != null && x.OldValue.Equals(x.NewValue)))
                            .Select(x => new DetailModel
                            {
                                FieldName = x.PropertyDisplayName,
                                OldValue = x.OldValue,
                                NewValue = x.NewValue
                            }).OrderBy(x => x.FieldName).ToList();

                        var header = new DetailModel()
                        {
                            NewValue = activityLog.EntityName,
                            OldValue = string.Empty,
                            FieldName = activityLog.EntityType.GetDescription()
                        };

                        result.Insert(0, header);
                    }

                    var associatedEntityId = activityLog.DomainId;
                    var associatedEntityModel = new DetailModel()
                    {
                        FieldName = "Associated Entity Name",
                        OldValue = string.Empty,
                        NewValue = string.Empty
                    };

                    switch (activityLog.DomainType)
                    {
                        case ActivityDomainType.Teacher:
                            var accountName = await _readContext.Accounts.Where(x => x.Id == associatedEntityId).Select(x => x.Name).FirstOrDefaultAsync();
                            if (accountName != null)
                            {
                                associatedEntityModel.NewValue = accountName;
                            }
                            break;

                        case ActivityDomainType.Student:
                            var student = await _readContext.Students.Where(x => x.Id == associatedEntityId).Select(x => new { StudentName = x.FirstName + ", " + x.LastName}).FirstOrDefaultAsync();
                            if (student != null)
                            {
                                associatedEntityModel.NewValue = student.StudentName;
                            }
                            break;

                        case ActivityDomainType.User:
                            var userName = await _readContext.Users.Where(x => x.Id == associatedEntityId).Select(x => new { UserName = x.FirstName + ", " + x.LastName }).FirstOrDefaultAsync();
                            if (userName != null)
                            {
                                associatedEntityModel.NewValue = userName.UserName;
                            }
                            break;
                    }

                    if (!associatedEntityModel.NewValue.IsNullOrEmpty())
                    {
                        result.Insert(0, associatedEntityModel);
                    }
                }
                return result;
            }
        }
    }
}
