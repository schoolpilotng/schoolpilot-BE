

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Attendance
{
    public class GetClassWeeklyAttendance
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid ClassRoomId { get; set; }

            public DateOnly StartDate { get; set; }

            public DateOnly EndDate { get; set; }
        }

        public class Result
        {
            public Guid ClassRoomId { get; set; }
            public DateOnly StartDate { get; set; }
            public DateOnly EndDate { get; set; }
            public List<StudentAttendanceRow> Students { get; set; } = new();
        }

        public class StudentAttendanceRow
        {
            public Guid StudentId { get; set; }
            public string FirstName { get; set; } = string.Empty;
            public string LastName { get; set; } = string.Empty;
            public string StudentUniqueId { get; set; } = string.Empty;

            public Dictionary<string, AttendanceStatus?> Days { get; set; } = new();
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext context)
            {
                _readContext = context;
            }

            public async Task<Result> Handle(
                Query request,
                CancellationToken cancellationToken)
            {
                var students = await _readContext.Students
                    .Where(s =>
                        s.AccountId == request.AccountId &&
                        s.ClassRoomId == request.ClassRoomId &&
                        s.Status == StudentStatus.Active &&
                        !s.IsDeprecated)
                    .Select(s => new
                    {
                        s.Id,
                        s.FirstName,
                        s.LastName,
                        s.StudentUniqueId,
                    })
                    .ToListAsync(cancellationToken);

                if (students.Count == 0)
                {
                    return new Result
                    {
                        ClassRoomId = request.ClassRoomId,
                        StartDate = request.StartDate,
                        EndDate = request.EndDate,
                        Students = new List<StudentAttendanceRow>(),
                    };
                }

                var studentIds = students.Select(s => s.Id).ToList();

                var sessions = await _readContext.AttendanceSessions
                    .Where(x =>
                        x.AccountId == request.AccountId &&
                        x.ClassId == request.ClassRoomId &&
                        x.AttendanceDate >= request.StartDate &&
                        x.AttendanceDate <= request.EndDate)
                    .Select(x => new
                    {
                        x.Id,
                        x.AttendanceDate,
                    })
                    .ToListAsync(cancellationToken);

                if (sessions.Count == 0)
                {
                    return new Result
                    {
                        ClassRoomId = request.ClassRoomId,
                        StartDate = request.StartDate,
                        EndDate = request.EndDate,
                        Students = students
                            .Select(s => new StudentAttendanceRow
                            {
                                StudentId = s.Id,
                                FirstName = s.FirstName ?? string.Empty,
                                LastName = s.LastName ?? string.Empty,
                                StudentUniqueId = s.StudentUniqueId ?? string.Empty,
                                Days = new Dictionary<string, AttendanceStatus?>(),
                            })
                            .ToList(),
                    };
                }

                var sessionIds = sessions.Select(s => s.Id).ToList();
                var sessionDateById = sessions.ToDictionary(s => s.Id, s => s.AttendanceDate);

                var records = await _readContext.AttendanceRecords
                    .Where(ar =>
                        sessionIds.Contains(ar.AttendanceSessionId) &&
                        studentIds.Contains(ar.StudentId))
                    .Select(ar => new
                    {
                        ar.StudentId,
                        ar.AttendanceSessionId,
                        ar.Status,
                    })
                    .ToListAsync(cancellationToken);

                var recordsByStudent = records
                    .GroupBy(r => r.StudentId)
                    .ToDictionary(
                        g => g.Key,
                        g => g
                            .GroupBy(r => sessionDateById[r.AttendanceSessionId])
                            .ToDictionary(
                                dg => dg.Key.ToString("yyyy-MM-dd"),
                                dg => (AttendanceStatus?)dg.First().Status));

                var rows = students
                    .Select(s =>
                    {
                        var days = recordsByStudent.TryGetValue(s.Id, out var map)
                            ? map
                            : new Dictionary<string, AttendanceStatus?>();

                        return new StudentAttendanceRow
                        {
                            StudentId = s.Id,
                            FirstName = s.FirstName ?? string.Empty,
                            LastName = s.LastName ?? string.Empty,
                            StudentUniqueId = s.StudentUniqueId ?? string.Empty,
                            Days = days,
                        };
                    })
                    .ToList();

                return new Result
                {
                    ClassRoomId = request.ClassRoomId,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    Students = rows,
                };
            }
        }
    }
}
