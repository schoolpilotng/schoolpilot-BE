

using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Attendance
{
    public class GetAttendanceDashboardStats
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public DateOnly TodayDate { get; set; }

            public DateOnly WeekStartDate { get; set; }
            public DateOnly WeekEndDate { get; set; }

            public int Month { get; set; }
            public int Year { get; set; }

            public Guid? ClassId { get; set; }
        }

        public class Result
        {
            public DashboardStats Stats { get; set; } = new();
        }

        public class DashboardStats
        {
            public decimal TodayRate { get; set; }
            public int PresentToday { get; set; }
            public int AbsentToday { get; set; }
            public decimal ComparedToYesterday { get; set; }

            public decimal WeekRate { get; set; }
            public int WeekPresent { get; set; }
            public int WeekAbsent { get; set; }

            public decimal MonthRate { get; set; }
            public int MonthPresent { get; set; }
            public int MonthAbsent { get; set; }

            public decimal TermRate { get; set; }
            public int TermPresent { get; set; }
            public int TermAbsent { get; set; }
            public int TermTotalSessions { get; set; }

            public int TotalStudents { get; set; }
            public int TotalClasses { get; set; }
            public int ClassesWithAttendance { get; set; }

            public string? ClassName { get; set; }
            public Guid? ClassId { get; set; }

            public string? CurrentTerm { get; set; }
            public string? CurrentSession { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IMapper _mapper;

            public Handler(ReadSchoolPilotContext context, IMapper mapper)
            {
                _readContext = context;
                _mapper = mapper;
            }

            public async Task<Result> Handle(Query message, CancellationToken cancellationToken)
            {
                var result = new Result();
                var stats = new DashboardStats();

                var school = await _readContext.Schools.Where(x => 
                x.AccountId == message.AccountId).FirstOrDefaultAsync();

                if (school == null)
                {
                    return result;
                }

                var currentTerm = school.CurrentTerm;   
                var currentSession = school.CurrentSessions;   

                stats.CurrentTerm = currentTerm.ToString();
                stats.CurrentSession = currentSession.ToString();

                var schoolId = school.Id;

                var todaySummary = await _readContext.AttendanceSummaries
                    .FirstOrDefaultAsync(x =>
                        x.AccountId == message.AccountId &&
                        x.SchoolId == schoolId &&
                        x.Term == currentTerm &&
                        x.Session == currentSession &&
                        x.AttendanceDate == message.TodayDate &&
                        (message.ClassId == null || x.ClassId == message.ClassId),
                        cancellationToken);

                if (todaySummary != null)
                {
                    stats.TodayRate = todaySummary.AttendanceRate;
                    stats.PresentToday = todaySummary.PresentCount;
                    stats.AbsentToday = todaySummary.AbsentCount;

                    var yesterdayDate = message.TodayDate.AddDays(-1);
                    var yesterdaySummary = await _readContext.AttendanceSummaries
                        .FirstOrDefaultAsync(x =>
                            x.AccountId == message.AccountId &&
                            x.SchoolId == schoolId &&
                            x.Term == currentTerm &&
                            x.Session == currentSession &&
                            x.AttendanceDate == yesterdayDate &&
                            (message.ClassId == null || x.ClassId == message.ClassId),
                            cancellationToken);

                    if (yesterdaySummary != null)
                    {
                        stats.ComparedToYesterday = Math.Round(stats.TodayRate - yesterdaySummary.AttendanceRate, 2);
                    }
                    else
                    {
                        stats.ComparedToYesterday = stats.TodayRate;
                    }
                }

                var weekSummary = await _readContext.AttendanceWeekSummaries
                    .FirstOrDefaultAsync(x =>
                        x.AccountId == message.AccountId &&
                        x.SchoolId == schoolId &&
                        x.Term == currentTerm &&
                        x.Session == currentSession &&
                        x.SchoolWeekStartDate == message.WeekStartDate &&
                        x.SchoolWeekEndDate == message.WeekEndDate &&
                        (message.ClassId == null || x.ClassId == message.ClassId),
                        cancellationToken);

                if (weekSummary != null)
                {
                    stats.WeekRate = weekSummary.AttendanceRate;
                    stats.WeekPresent = weekSummary.PresentCount;
                    stats.WeekAbsent = weekSummary.AbsentCount;
                }

                var monthSummary = await _readContext.AttendanceMonthSummaries
                    .FirstOrDefaultAsync(x =>
                        x.AccountId == message.AccountId &&
                        x.SchoolId == schoolId &&
                        x.Term == currentTerm &&
                        x.Session == currentSession &&
                        x.Month == message.Month &&
                        x.Year == message.Year &&
                        (message.ClassId == null || x.ClassId == message.ClassId),
                        cancellationToken);

                if (monthSummary != null)
                {
                    stats.MonthRate = monthSummary.AttendanceRate;
                    stats.MonthPresent = monthSummary.PresentCount;
                    stats.MonthAbsent = monthSummary.AbsentCount;
                }

                var studentQuery = _readContext.Students
                    .Where(s =>
                        s.AccountId == message.AccountId &&
                        s.Status == StudentStatus.Active &&
                        !s.IsDeprecated);

                if (message.ClassId.HasValue)
                {
                    studentQuery = studentQuery.Where(s => s.ClassRoomId == message.ClassId.Value);
                }

                var studentIds = await studentQuery
                    .Select(s => s.Id)
                    .ToListAsync(cancellationToken);

                if (studentIds.Any())
                {
                    var termSummaries = await _readContext.StudentTermAttendanceSummaries
                        .Where(x =>
                            x.AccountId == message.AccountId &&
                            x.SchoolId == schoolId &&
                            x.Term == currentTerm &&
                            x.Session == currentSession &&
                            studentIds.Contains(x.StudentId))
                        .ToListAsync(cancellationToken);

                    if (termSummaries.Any())
                    {
                        var totalSessions = termSummaries.Sum(x => x.TotalSessions);
                        var totalPresent = termSummaries.Sum(x => x.TotalDaysPresent);
                        var totalAbsent = termSummaries.Sum(x => x.TotalDaysAbsent);

                        stats.TermRate = totalSessions > 0
                            ? Math.Round((decimal)totalPresent / totalSessions * 100, 2)
                            : 0;
                        stats.TermPresent = totalPresent;
                        stats.TermAbsent = totalAbsent;
                        stats.TermTotalSessions = totalSessions;
                    }
                }

                if (message.ClassId.HasValue)
                {
                    var classEntity = await _readContext.Classes
                        .FirstOrDefaultAsync(x =>
                            x.Id == message.ClassId.Value &&
                            x.AccountId == message.AccountId &&
                            x.SchoolId == schoolId,
                            cancellationToken);

                    stats.ClassName = classEntity?.ClassName;
                    stats.ClassId = message.ClassId;
                    stats.TotalStudents = await _readContext.Students
                        .CountAsync(x =>
                            x.ClassRoomId == message.ClassId.Value &&
                            x.AccountId == message.AccountId &&
                            x.Status == StudentStatus.Active,
                            cancellationToken);
                    stats.TotalClasses = 1;
                    stats.ClassesWithAttendance = todaySummary != null ? 1 : 0;
                }
                else
                {
                    stats.TotalClasses = await _readContext.Classes
                        .CountAsync(x =>
                            x.AccountId == message.AccountId &&
                            x.SchoolId == schoolId,
                            cancellationToken);

                    stats.TotalStudents = await _readContext.Students
                        .CountAsync(x =>
                            x.AccountId == message.AccountId &&
                            x.Status == StudentStatus.Active,
                            cancellationToken);

                    var sessionsToday = await _readContext.AttendanceSessions
                        .Where(x =>
                            x.AccountId == message.AccountId &&
                            x.SchoolId == schoolId &&
                            x.Term == currentTerm &&
                            x.Sessions == currentSession &&
                            x.AttendanceDate == message.TodayDate &&
                            x.Status != AttendanceSessionStatus.Cancelled)
                        .Select(x => x.ClassId)
                        .Distinct()
                        .CountAsync(cancellationToken);

                    stats.ClassesWithAttendance = sessionsToday;
                }

                result.Stats = stats;
                return result;
            }
        }
    }
}
