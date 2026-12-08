

using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Dashboard
{
    public static class GetDashboardCounts
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }

            public Guid? SchoolId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public int ActiveStudentCount { get; set; }
            public int ActiveTeacherCount { get; set; }

            public int NumberOfMaleStudents { get; set; }

            public int NumberOfFemaaleStudents { get; set; }

            public int NumberOfClassRooms { get; set; }

            public int NumberOfParents { get; set; }

            public Result(string errorMessage) : base(errorMessage)
            {
            }

            public Result()
            {
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s => s.AccountId == request.AccountId && !s.IsDeprecated, cancellationToken);

                if (school == null)
                {
                    Logger.Error($"No active school found for AccountId {request.AccountId}");
                    return new Result("No active school found for the specified account.");
                }

                var activeTeacherCount = await _readContext.UserAffiliations
                    .CountAsync(s => s.AccountId == request.AccountId
                                     && s.SchoolId == school.Id
                                     && s.Status == UserStatus.Active
                                     && !s.IsDeprecated
                                     && s.Roles.Any(r => r.Role == UserRole.Teacher),
                        cancellationToken);

                var activeParentCount = await _readContext.UserAffiliations
                    .CountAsync(s => s.AccountId == request.AccountId
                                     && s.SchoolId == school.Id
                                     && s.Status == UserStatus.Active
                                     && !s.IsDeprecated
                                     && s.Roles.Any(r => r.Role == UserRole.Parent),
                        cancellationToken);

                var studentGenderStats = await _readContext.Students
                    .Where(s => s.AccountId == request.AccountId
                                && s.SchoolId == school.Id
                                && s.Status == StudentStatus.Active
                                && !s.IsDeprecated)
                    .GroupBy(s => s.Gender)
                    .Select(g => new
                    {
                        Gender = g.Key,
                        Count = g.Count()
                    })
                    .ToListAsync(cancellationToken);

                var classRoomcount = await _readContext.Classes
                    .CountAsync(c => c.AccountId == request.AccountId
                    && c.SchoolId == school.Id
                    && c.IsActive == true
                    && !c.IsDeprecated);

                int maleCount = studentGenderStats.FirstOrDefault(x => x.Gender == Gender.Male)?.Count ?? 0;
                int femaleCount = studentGenderStats.FirstOrDefault(x => x.Gender == Gender.Female)?.Count ?? 0;
                int totalStudents = maleCount + femaleCount;

                return new Result
                {
                    ActiveStudentCount = totalStudents,
                    ActiveTeacherCount = activeTeacherCount,
                    NumberOfMaleStudents = maleCount,
                    NumberOfFemaaleStudents = femaleCount,
                    NumberOfClassRooms = classRoomcount,
                    NumberOfParents = activeParentCount,
                };
            }
        }
    }
}