using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Attendance;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Attendance
{
    public class BulkMarkAttendance
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid SessionId { get; set; }

            public List<StudentAttendanceModel> Attendances { get; set; }

            public bool AutoCompleteSession { get; set; } = false;
        }

        public class StudentAttendanceModel
        {
            public Guid StudentId { get; set; }
            public AttendanceStatus Status { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public string Message { get; set; }
            public int ProcessedCount { get; set; }
            public int SuccessCount { get; set; }
            public int FailedCount { get; set; }
            public List<string> Errors { get; set; } = new();

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status) : base(status)
            {
                Message = status.ToString();
            }

            public Result(int processedCount, int successCount, int failedCount, string message)
                : base(HttpStatusCode.OK)
            {
                ProcessedCount = processedCount;
                SuccessCount = successCount;
                FailedCount = failedCount;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadWriteSchoolPilotContext readWriteContext, ReadSchoolPilotContext readContext)
            {
                _readWriteContext = readWriteContext;
                _readContext = readContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var session = await _readContext.AttendanceSessions
                    .FirstOrDefaultAsync(x =>
                        x.Id == request.SessionId &&
                        x.AccountId == request.AccountId &&
                        x.Status == AttendanceSessionStatus.Active,
                        cancellationToken);

                if (session == null)
                {
                    return new Result("Attendance session not found or is not active.");
                }

                var duplicateIds = request.Attendances
                    .GroupBy(x => x.StudentId)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();

                if (duplicateIds.Any())
                {
                    return new Result($"Duplicate student IDs found: {string.Join(", ", duplicateIds)}");
                }

                var studentIds = request.Attendances.Select(x => x.StudentId).ToList();
                var students = await _readContext.Students
                    .Where(x => studentIds.Contains(x.Id) && x.AccountId == request.AccountId && !x.IsDeprecated)
                    .Select(x => x.Id)
                    .ToListAsync(cancellationToken);

                var invalidStudentIds = studentIds.Except(students).ToList();
                if (invalidStudentIds.Any())
                {
                    return new Result($"Invalid student IDs found: {string.Join(", ", invalidStudentIds)}");
                }

                var existingRecords = await _readContext.AttendanceRecords
                    .Where(x =>
                        x.AttendanceSessionId == request.SessionId &&
                        studentIds.Contains(x.StudentId))
                    .ToListAsync(cancellationToken);

                var recordsToAdd = new List<AttendanceRecord>();
                var recordsToUpdate = new List<AttendanceRecord>();
                var errors = new List<string>();

                foreach (var attendance in request.Attendances)
                {
                    try
                    {
                        var existingRecord = existingRecords
                            .FirstOrDefault(x => x.StudentId == attendance.StudentId);

                        if (existingRecord == null)
                        {
                            var newRecord = new AttendanceRecord
                            {
                                Id = SequentialGuid.Create(),
                                AttendanceSessionId = request.SessionId,
                                StudentId = attendance.StudentId,
                                Status = attendance.Status,
                                CreatedBy = request.UserId,
                            };

                            recordsToAdd.Add(newRecord);
                        }
                        else
                        {
                            existingRecord.Status = attendance.Status;
                            existingRecord.ModifiedBy = request.UserId;

                            recordsToUpdate.Add(existingRecord);
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"Error processing student {attendance.StudentId}: {ex.Message}");
                    }
                }

                try
                {
                    if (recordsToAdd.Any())
                    {
                        await _readWriteContext.AttendanceRecords.AddRangeAsync(recordsToAdd, cancellationToken);
                    }

                    if (recordsToUpdate.Any())
                    {
                        _readWriteContext.AttendanceRecords.UpdateRange(recordsToUpdate);
                    }

                    await _readWriteContext.SaveChangesAsync(cancellationToken);

                    await UpdateAllSummaries(request.AccountId, request.SessionId, cancellationToken);

                    if (request.AutoCompleteSession)
                    {
                        session.Status = AttendanceSessionStatus.Completed;
                        session.ModifiedBy = request.UserId;
                        await _readWriteContext.SaveChangesAsync(cancellationToken);
                    }

                    var successCount = recordsToAdd.Count + recordsToUpdate.Count;

                    return new Result(
                        request.Attendances.Count,
                        successCount,
                        errors.Count,
                        $"Successfully processed {successCount} attendance records. {errors.Count} errors.");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Error processing bulk attendance");
                    return new Result(HttpStatusCode.InternalServerError);
                }
            }

            private async Task UpdateAllSummaries(Guid accountId, Guid sessionId, CancellationToken cancellationToken)
            {
                try
                {
                    var session = await _readContext.AttendanceSessions
                        .FirstOrDefaultAsync(x => x.Id == sessionId && x.AccountId == accountId, cancellationToken);

                    if (session == null)
                    {
                        Logger.Warn($"Session {sessionId} not found for summary update");
                        return;
                    }

                    await UpdateAttendanceSummary(accountId, session, cancellationToken);

                    await UpdateWeekSummary(accountId, session, cancellationToken);

                    await UpdateMonthSummary(accountId, session, cancellationToken);

                    await UpdateStudentTermSummary(accountId, session, cancellationToken);

                    Logger.Info($"All attendance summaries updated for session {sessionId}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Error updating attendance summaries for session {sessionId}");
                    throw;
                }
            }

            private async Task UpdateAttendanceSummary(Guid accountId, AttendanceSession session, CancellationToken cancellationToken)
            {
                try
                {


                    var records = await _readContext.AttendanceRecords
                        .Where(r => r.AttendanceSessionId == session.Id)
                        .ToListAsync(cancellationToken);

                    var totalStudents = records.Count;
                    var presentCount = records.Count(r => r.Status == AttendanceStatus.Present);
                    var absentCount = records.Count(r => r.Status == AttendanceStatus.Absent);

                    var attendanceRate = totalStudents > 0
                        ? Math.Round((decimal)presentCount / totalStudents * 100, 2)
                        : 0;
                    var absenteeRate = totalStudents > 0
                        ? Math.Round((decimal)absentCount / totalStudents * 100, 2)
                        : 0;

                    var summary = await _readWriteContext.AttendanceSummaries
                        .FirstOrDefaultAsync(x =>
                            x.AccountId == accountId &&
                            x.AttendanceSessionId == session.Id,
                            cancellationToken);

                    if (summary == null)
                    {
                        summary = new AttendanceSummary
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = accountId,
                            SchoolId = session.SchoolId,
                            ClassId = session.ClassId,
                            AttendanceSessionId = session.Id,
                            Term = session.Term,
                            Session = session.Sessions,
                            AttendanceDate = session.AttendanceDate,
                        };
                        await _readWriteContext.AttendanceSummaries.AddAsync(summary, cancellationToken);
                    }

                    summary.TotalStudents = totalStudents;
                    summary.PresentCount = presentCount;
                    summary.AbsentCount = absentCount;
                    summary.AttendanceRate = attendanceRate;
                    summary.AbsenteeRate = absenteeRate;
                    summary.LastUpdated = DateTime.UtcNow;

                    await _readWriteContext.SaveChangesAsync(cancellationToken);

                    Logger.Info($"Attendance summary updated for session {session.Id}. Total: {totalStudents}, Present: {presentCount}, Absent: {absentCount}, Rate: {attendanceRate}%");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Error updating attendance summary for session {session.Id}");
                    throw;
                }
            }

            private async Task UpdateWeekSummary(Guid accountId, AttendanceSession session, CancellationToken cancellationToken)
            {
                var date = session.AttendanceDate;  
                var weekNumber = GetWeekNumber(date);
                var weekStart = GetSchoolWeekStartDate(date);
                var weekEnd = GetSchoolWeekEndDate(date);

                var sessionIds = await _readContext.AttendanceSessions
                    .Where(s =>
                        s.AccountId == accountId &&
                        s.ClassId == session.ClassId &&
                        s.Term == session.Term &&
                        s.Sessions == session.Sessions &&
                        s.AttendanceDate >= weekStart &&
                        s.AttendanceDate <= weekEnd &&
                        s.Status != AttendanceSessionStatus.Cancelled)
                    .Select(s => s.Id)
                    .ToListAsync(cancellationToken);

                var records = await _readContext.AttendanceRecords
                    .Where(r => sessionIds.Contains(r.AttendanceSessionId))
                    .ToListAsync(cancellationToken);

                var uniqueStudents = records.Select(r => r.StudentId).Distinct().Count();
                var totalDays = sessionIds.Count;
                var presentCount = records.Count(r => r.Status == AttendanceStatus.Present);
                var absentCount = records.Count(r => r.Status == AttendanceStatus.Absent);

                var attendanceRate = uniqueStudents > 0 && totalDays > 0
                    ? Math.Round((decimal)presentCount / (uniqueStudents * totalDays) * 100, 2)
                    : 0;
                var absenteeRate = uniqueStudents > 0 && totalDays > 0
                    ? Math.Round((decimal)absentCount / (uniqueStudents * totalDays) * 100, 2)
                    : 0;

                var summary = await _readWriteContext.AttendanceWeekSummaries
                    .FirstOrDefaultAsync(x =>
                        x.AccountId == accountId &&
                        x.SchoolId == session.SchoolId &&
                        x.ClassId == session.ClassId &&
                        x.Term == session.Term &&
                        x.Session == session.Sessions &&
                        x.WeekNumber == weekNumber,
                        cancellationToken);

                if (summary == null)
                {
                    summary = new AttendanceWeekSummary
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = accountId,
                        SchoolId = session.SchoolId,
                        ClassId = session.ClassId,
                        Term = session.Term,
                        Session = session.Sessions,
                        WeekNumber = weekNumber,
                        SchoolWeekStartDate = weekStart,
                        SchoolWeekEndDate = weekEnd,
                        CreatedOn = DateTime.UtcNow,
                    };
                    await _readWriteContext.AttendanceWeekSummaries.AddAsync(summary, cancellationToken);
                }

                summary.TotalStudents = uniqueStudents;
                summary.TotalDays = totalDays;
                summary.PresentCount = presentCount;
                summary.AbsentCount = absentCount;
                summary.AttendanceRate = attendanceRate;
                summary.AbsenteeRate = absenteeRate;
                summary.LastUpdated = DateTime.UtcNow;
                summary.ModifiedOn = DateTime.UtcNow;

                await _readWriteContext.SaveChangesAsync(cancellationToken);

            }

            private async Task UpdateMonthSummary(Guid accountId, AttendanceSession session, CancellationToken cancellationToken)
            {
                var month = session.AttendanceDate.Month;
                var year = session.AttendanceDate.Year;

                var sessionIds = await _readContext.AttendanceSessions
                    .Where(s =>
                        s.AccountId == accountId &&
                        s.ClassId == session.ClassId &&
                        s.Term == session.Term &&
                        s.Sessions == session.Sessions &&
                        s.AttendanceDate.Month == month &&
                        s.AttendanceDate.Year == year &&
                        s.Status != AttendanceSessionStatus.Cancelled)
                    .Select(s => s.Id)
                    .ToListAsync(cancellationToken);

                var records = await _readContext.AttendanceRecords
                    .Where(r => sessionIds.Contains(r.AttendanceSessionId))
                    .ToListAsync(cancellationToken);

                var uniqueStudents = records.Select(r => r.StudentId).Distinct().Count();
                var totalDays = sessionIds.Count;
                var presentCount = records.Count(r => r.Status == AttendanceStatus.Present);
                var absentCount = records.Count(r => r.Status == AttendanceStatus.Absent);

                var attendanceRate = uniqueStudents > 0 && totalDays > 0
                    ? Math.Round((decimal)presentCount / (uniqueStudents * totalDays) * 100, 2)
                    : 0;
                var absenteeRate = uniqueStudents > 0 && totalDays > 0
                    ? Math.Round((decimal)absentCount / (uniqueStudents * totalDays) * 100, 2)
                    : 0;

                var summary = await _readWriteContext.AttendanceMonthSummaries
                   .FirstOrDefaultAsync(x =>
                       x.AccountId == accountId &&
                       x.SchoolId == session.SchoolId &&
                       x.ClassId == session.ClassId &&
                       x.Term == session.Term &&
                       x.Session == session.Sessions &&
                       x.Month == month &&
                       x.Year == year,
                       cancellationToken);

                if (summary == null)
                {
                    summary = new AttendanceMonthSummary
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = accountId,
                        SchoolId = session.SchoolId,
                        ClassId = session.ClassId,
                        Term = session.Term,
                        Session = session.Sessions,
                        Month = month,
                        Year = year,
                        CreatedOn = DateTime.UtcNow,
                    };
                    await _readWriteContext.AttendanceMonthSummaries.AddAsync(summary, cancellationToken);
                }

                summary.TotalStudents = uniqueStudents;
                summary.TotalDays = totalDays;
                summary.PresentCount = presentCount;
                summary.AbsentCount = absentCount;
                summary.AttendanceRate = attendanceRate;
                summary.AbsenteeRate = absenteeRate;
                summary.LastUpdated = DateTime.UtcNow;
                summary.ModifiedOn = DateTime.UtcNow;

                await _readWriteContext.SaveChangesAsync(cancellationToken);
            }

            private async Task UpdateStudentTermSummary(Guid accountId, AttendanceSession session, CancellationToken cancellationToken)
            {
                var studentIds = await _readContext.AttendanceRecords
                    .Where(r => r.AttendanceSessionId == session.Id)
                    .Select(r => r.StudentId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var sessionIds = await _readContext.AttendanceSessions
                    .Where(s =>
                        s.AccountId == accountId &&
                        s.Term == session.Term &&
                        s.Sessions == session.Sessions 
                        )
                    .Select(s => s.Id)
                    .ToListAsync(cancellationToken);

                foreach (var studentId in studentIds)
                {
                    var records = await _readContext.AttendanceRecords
                        .Where(r =>
                            r.StudentId == studentId &&
                            sessionIds.Contains(r.AttendanceSessionId))
                        .ToListAsync(cancellationToken);

                    var totalSessions = records.Count;
                    var presentDays = records.Count(r => r.Status == AttendanceStatus.Present);
                    var absentDays = records.Count(r => r.Status == AttendanceStatus.Absent);

                    var attendancePercentage = totalSessions > 0
                        ? Math.Round((decimal)presentDays / totalSessions * 100, 2)
                        : 0;
                    var absenteePercentage = totalSessions > 0
                        ? Math.Round((decimal)absentDays / totalSessions * 100, 2)
                        : 0;

                    var studentClass = await _readWriteContext.Students
                        .Where(sc => sc.Id == studentId && sc.AccountId == accountId && sc.Status == StudentStatus.Active)
                        .OrderByDescending(sc => sc.CreatedOn)
                        .FirstOrDefaultAsync(cancellationToken);

                    var summary = await _readWriteContext.StudentTermAttendanceSummaries
                        .FirstOrDefaultAsync(x =>
                            x.AccountId == accountId &&
                            x.SchoolId == session.SchoolId &&
                            x.StudentId == studentId &&
                            x.Term == session.Term &&
                            x.Session == session.Sessions,
                            cancellationToken);

                    if (summary == null)
                    {
                        summary = new StudentTermAttendanceSummary
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = accountId,
                            SchoolId = session.SchoolId,
                            StudentId = studentId,
                            ClassId = studentClass?.ClassRoomId ?? Guid.Empty,
                            Term = session.Term,
                            Session = session.Sessions,
                            CreatedOn = DateTime.UtcNow,
                        };
                        await _readWriteContext.StudentTermAttendanceSummaries.AddAsync(summary, cancellationToken);
                    }
                    else
                    {
                        if (studentClass != null && summary.ClassId != studentClass.ClassRoomId)
                        {
                            summary.ClassId = studentClass.ClassRoomId;
                        }
                    }

                    summary.TotalDaysPresent = presentDays;
                    summary.TotalDaysAbsent = absentDays;
                    summary.TotalSessions = totalSessions;
                    summary.AttendancePercentage = attendancePercentage;
                    summary.AbsenteePercentage = absenteePercentage;
                    summary.LastUpdated = DateTime.UtcNow;

                    await _readWriteContext.SaveChangesAsync(cancellationToken);
                }
            }

            private static int GetWeekNumber(DateOnly date)
            {
                var startOfYear = new DateTime(date.Year, 1, 1);
                var dayOfYear = date.DayOfYear;
                var weekNumber = (dayOfYear - (int)startOfYear.DayOfWeek + 7) / 7;
                return weekNumber;
            }

            private static DateOnly GetSchoolWeekStartDate(DateOnly date)
            {
                var dayOfWeek = (int)date.DayOfWeek;

                var daysToSubtract = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
                var startOfWeek = date.AddDays(-daysToSubtract);
                return startOfWeek;
            }

            private static DateOnly GetSchoolWeekEndDate(DateOnly date)
            {
                var dayOfWeek = (int)date.DayOfWeek;

                var daysToAdd = dayOfWeek == 0 ? 5 : 5 - (dayOfWeek - 1);
                var endOfWeek = date.AddDays(daysToAdd);
                return endOfWeek;
            }
        }
    }
}