

using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Students;

namespace SchoolPilot.Infrastructure.Queries.Attendance
{
    public static class GetAttendanceSessionDetails
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid SessionId { get; set; }
        }

        public class Result
        {
            public SessionInfo Session { get; set; } = new();
            public List<StudentAttendanceDto> Students { get; set; } = new();
        }

        public class SessionInfo
        {
            public Guid Id { get; set; }
            public Guid ClassId { get; set; }
            public string ClassName { get; set; } = string.Empty;
            public SchoolLevel ClassLevel { get; set; }
            public DateOnly AttendanceDate { get; set; }
            public SchoolTerms Term { get; set; }
            public SchoolSessions Session { get; set; }
            public AttendanceType Type { get; set; }
            public AttendanceSessionStatus Status { get; set; }
            public int TotalStudents { get; set; }
            public int PresentCount { get; set; }
            public int AbsentCount { get; set; }
            public int LateCount { get; set; }
            public int ExcusedCount { get; set; }
            public decimal AttendanceRate { get; set; }
        }

        public class StudentAttendanceDto
        {
            public Guid StudentId { get; set; }
            public string FirstName { get; set; } = string.Empty;
            public string LastName { get; set; } = string.Empty;
            public Gender Gender { get; set; }
            public Guid? PhotoAssetId { get; set; }
            public AttendanceRecordDto? AttendanceRecord { get; set; }
        }

        public class AttendanceRecordDto
        {
            public Guid Id { get; set; }
            public AttendanceStatus Status { get; set; }
            public DateTime? CheckInTime { get; set; }
            public DateTime? CheckOutTime { get; set; }
            public string? Remarks { get; set; }
            public bool IsExcused { get; set; }
            public string? ExcuseReason { get; set; }
            public Guid? ExcusedBy { get; set; }
            public DateTime? ExcusedOn { get; set; }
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
                var session = await _readContext.AttendanceSessions
                    .FirstOrDefaultAsync(x => x.Id == message.SessionId && x.AccountId == message.AccountId, cancellationToken);

                if (session == null)
                {
                    throw new Exception("Attendance session not found");
                }

                var classEntity = await _readContext.Classes
                    .FirstOrDefaultAsync(x => x.Id == session.ClassId && x.AccountId == message.AccountId, cancellationToken);

                if (classEntity == null)
                {
                    throw new Exception("Class not found");
                }

                var studentsInClass = await _readContext.Students
                    .Where(sc => sc.ClassRoomId == session.ClassId
                                 && sc.AccountId == message.AccountId
                                 && sc.Status == StudentStatus.Active)
                    .Select(sc => new StudentAttendanceDto
                    {
                        StudentId = sc.Id,
                        FirstName = sc.FirstName ?? string.Empty,
                        LastName = sc.LastName ?? string.Empty,
                        Gender = sc.Gender,
                        PhotoAssetId = sc.PhotoAssetId
                    })
                    .ToListAsync(cancellationToken);

                var attendanceRecords = await _readContext.AttendanceRecords
                    .Where(ar => ar.AttendanceSessionId == message.SessionId)
                    .ToDictionaryAsync(
                        ar => ar.StudentId,
                        ar => new AttendanceRecordDto
                        {
                            Id = ar.Id,
                            Status = ar.Status
                        },
                        cancellationToken
                    );

                foreach (var student in studentsInClass)
                {
                    if (attendanceRecords.TryGetValue(student.StudentId, out var record))
                    {
                        student.AttendanceRecord = record;
                    }
                }

                var totalStudents = studentsInClass.Count;
                var presentCount = studentsInClass.Count(s => s.AttendanceRecord != null && s.AttendanceRecord.Status == AttendanceStatus.Present);
                var absentCount = studentsInClass.Count(s => s.AttendanceRecord != null && s.AttendanceRecord.Status == AttendanceStatus.Absent);
                var markedCount = studentsInClass.Count(s => s.AttendanceRecord != null);
                var attendanceRate = markedCount > 0 ? (decimal)presentCount / markedCount * 100 : 0;

                var result = new Result
                {
                    Session = new SessionInfo
                    {
                        Id = session.Id,
                        ClassId = session.ClassId,
                        ClassName = classEntity.ClassName ?? "Not available",
                        ClassLevel = session.Level,
                        AttendanceDate = session.AttendanceDate,
                        Term = session.Term,
                        Session = session.Sessions,
                        Type = session.Type,
                        Status = session.Status,
                        TotalStudents = totalStudents,
                        PresentCount = presentCount,
                        AbsentCount = absentCount,
                        AttendanceRate = Math.Round(attendanceRate, 2)
                    },
                    Students = studentsInClass
                };

                return result;
            }
        }
    }
}
