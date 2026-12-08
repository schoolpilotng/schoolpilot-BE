using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Commands.Remarks;
using System.Net;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class CreateClass
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public SchoolClassRooms ClassValue { get; set; }
            public SchoolLevel ClassLevel { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid ClassId { get; set; }
            public string Message { get; set; }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status) : base(status)
            {
                Message = status.ToString();
            }

            public Result(Guid classId, string message)
            {
                ClassId = classId;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IMethodExecutionHelper _executionHelper;    

            public Handler(
                ReadWriteSchoolPilotContext readWriteContext,
                ReadSchoolPilotContext readContext,
                IMethodExecutionHelper executionHelper)
            {
                _readWriteContext = readWriteContext;
                _readContext = readContext;
                _executionHelper = executionHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(
                        s => s.AccountId == request.AccountId && !s.IsDeprecated,
                        cancellationToken);

                if (school == null)
                {
                    Logger.Error($"No school found for AccountId {request.AccountId}");
                    return new Result("No school found for the specified account");
                }

                var className = request.ClassValue.GetEnumDescription();
                var existingClass = await _readContext.Classes.AnyAsync(
                    c => c.AccountId == request.AccountId &&
                         c.ClassName == className &&
                         !c.IsDeprecated,
                    cancellationToken);

                if (existingClass)
                    return new Result($"Class '{className}' already exists");

                var newClass = new ClassRoom
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    SchoolId = school.Id,
                    ClassName = className,
                    ClassLevel = request.ClassLevel,
                    IsActive = true
                };

                await _readWriteContext.Classes.AddAsync(newClass, cancellationToken);

                var activityLog = new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = newClass.Id,
                    DomainType = ActivityDomainType.Class,
                    EntityId = newClass.Id,
                    EntityType = ActivityEntityType.Class,
                    ActionId = (int)ActivityLogClassAction.CreateClass,
                    EntityName = className
                };
                await _readWriteContext.ActivityLogs.AddAsync(activityLog, cancellationToken);

                try
                {
                    if (await _readWriteContext.SaveChangesAsync(cancellationToken) > 0)
                    {
                        Logger.Info($"Class '{className}' created successfully");

                        _executionHelper.ExecuteOnAnything<SaveRemarkSystem.Handler>(x => x.Handle(new SaveRemarkSystem.Command
                        {
                            AccountId = request.AccountId,
                            UserId = request.UserId,
                            ClassId = newClass.Id,
                            Remarks = new List<SaveRemarkSystem.RemarkBoundaryDto>
                            {
                                new() { LowerBound = 0, UpperBound = 39, Descriptor = "Unsatisfactory. You must improve significantly to meet the standard." },
                                new() { LowerBound = 40, UpperBound = 44, Descriptor = "Poor performance. You need to work harder and focus more." },
                                new() { LowerBound = 45, UpperBound = 49, Descriptor = "Fair attempt. You passed, but more effort is needed." },
                                new() { LowerBound = 50, UpperBound = 59, Descriptor = "Good job. You met expectations, but there's room to aim higher." },
                                new() { LowerBound = 60, UpperBound = 69, Descriptor = "Very good performance. Keep up the strong effort." },
                                new() { LowerBound = 70, UpperBound = 100, Descriptor = "Excellent work! Outstanding understanding and presentation." }
                            }
                        }, cancellationToken));

                        return new Result(newClass.Id, $"Class '{className}' created successfully");
                    }

                    return new Result("Failed to save the class");
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Database error creating class");
                    return new Result("Failed to create class due to database error");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Unexpected error creating class");
                    return new Result("An unexpected error occurred while creating class");
                }
            }
        }
    }
}