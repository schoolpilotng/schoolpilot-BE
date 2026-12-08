

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public class AssignFormTeacher
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            [Required]
            public Guid ClassId { get; set; }

            [Required]
            public Guid TeacherAffiliationId { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid ClassId { get; set; }
            public string ClassName { get; set; }
            public string Message { get; set; }

            public Result(string errorMessage, string propertyName) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status) : base(status)
            {
                Message = status.ToString();
            }

            public Result(Guid classId, string className, string message)
            {
                ClassId = classId;
                ClassName = className;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;

            public Handler(ReadWriteSchoolPilotContext readWriteContext)
            {
                _readWriteContext = readWriteContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var classRoom = await _readWriteContext.Classes
                    .FirstOrDefaultAsync(c => c.Id == request.ClassId &&
                                             c.AccountId == request.AccountId &&
                                             !c.IsDeprecated, cancellationToken);

                if (classRoom == null)
                {
                    Logger.Error($"Class with ID {request.ClassId} not found for AccountId {request.AccountId}");
                    return new Result("Class not found", nameof(request.ClassId));
                }

                var teacherExists = await _readWriteContext.UserAffiliations
                    .AnyAsync(u =>
                        u.UserId == request.TeacherAffiliationId &&
                        u.AccountId == request.AccountId &&
                        !u.IsDeprecated,
                        cancellationToken);

                if (!teacherExists)
                {
                    Logger.Warn($"Teacher affiliation does not exist. Id={request.TeacherAffiliationId}");
                    return new Result("Teacher not found", nameof(request.TeacherAffiliationId));
                }


                var previousFormTeacherId = classRoom.UserAffiliationId;

                classRoom.UserAffiliationId = request.TeacherAffiliationId;

                var activityLog = new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = classRoom.Id,
                    DomainType = ActivityDomainType.Class,
                    EntityId = classRoom.Id,
                    EntityType = ActivityEntityType.Class,
                    ActionId = (int)ActivityLogClassAction.AssignFormTeacher,
                    EntityName = $"{classRoom.ClassName}",
                    ExtraDetails = previousFormTeacherId.HasValue ?
                        $"Reassigned from teacher {previousFormTeacherId} to {request.TeacherAffiliationId}" :
                        $"Assigned teacher {request.TeacherAffiliationId}"
                };

                await _readWriteContext.ActivityLogs.AddAsync(activityLog, cancellationToken);

                try
                {
                    var saveResult = await _readWriteContext.SaveChangesAsync(cancellationToken);
                    if (saveResult > 0)
                    {
                        Logger.Info($"Successfully assigned form teacher {request.TeacherAffiliationId} to class {classRoom.ClassName} (ID: {classRoom.Id})");
                        return new Result(classRoom.Id, classRoom.ClassName, $"Form teacher assigned successfully to {classRoom.ClassName}");
                    }

                    Logger.Error("Failed to save form teacher assignment");
                    return new Result("Failed to assign form teacher");
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Error assigning form teacher to class");
                    return new Result($"Error assigning form teacher: {ex.InnerException?.Message}");
                }
            }
        }
    }
}
