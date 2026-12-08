

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Attendance;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Attendance
{
    public static class CreateAttendanceSession
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }

            public DateOnly AttendanceDate { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid SessionId { get; set; }
            public string Message { get; set; }
            public int StudentsCount { get; set; }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status) : base(status)
            {
                Message = status.ToString();
            }

            public Result(Guid sessionId, string message, int studentsCount)
            {
                SessionId = sessionId;
                Message = message;
                StudentsCount = studentsCount;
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
                var dateTime = request.AttendanceDate.ToDateTime(TimeOnly.MinValue);
                if (dateTime.IsWeekend())
                {
                    var dayName = request.AttendanceDate.DayOfWeek.ToString();
                    return new Result($"Attendance cannot be taken on {dayName}s (weekend). Please select a weekday (Monday to Friday).");
                }

                var classEntity = await _readWriteContext.Classes
                    .FirstOrDefaultAsync(x => x.Id == request.ClassId && x.AccountId == request.AccountId, cancellationToken);

                if (classEntity == null)
                {
                    return new Result("Class not found.");
                }

                var school = await _readWriteContext.Schools
                   .FirstOrDefaultAsync(
                       s => s.Id == classEntity.SchoolId && s.AccountId == request.AccountId,
                       cancellationToken);

                if (school == null)
                {
                    return new Result("School could not be found.");
                }

                if (!school.CurrentTerm.HasValue)
                {
                    return new Result("Current term is not configured for this school. Please set it in School Settings.");
                }

                if (!school.CurrentSessions.HasValue)
                {
                    return new Result("Current session is not configured for this school. Please set it in School Settings.");
                }

                var term = school.CurrentTerm.Value;
                var sessionSchoolSession = school.CurrentSessions.Value;


                var session = new AttendanceSession
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    SchoolId = classEntity.SchoolId,
                    ClassId = request.ClassId,
                    Level = classEntity.ClassLevel,
                    Term = term,
                    Sessions = sessionSchoolSession,
                    AttendanceDate = request.AttendanceDate,
                    Type = AttendanceType.Daily,
                    Status = AttendanceSessionStatus.Active,
                    CreatedBy = request.UserId,
                };

                try
                {
                    _readWriteContext.AttendanceSessions.Add(session);
                    await _readWriteContext.SaveChangesAsync(cancellationToken);

                    return new Result(HttpStatusCode.Created);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Error creating attendance session");
                    return new Result(HttpStatusCode.InternalServerError);
                }
            }
        }
    }
}
