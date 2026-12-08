using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Infrastructure.Commands.Attendance;
using System;

namespace SchoolPilot.Host.Hangfire
{
    public class DailyAttendanceSessionJob
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DailyAttendanceSessionJob> _logger;

        public DailyAttendanceSessionJob(
            IServiceScopeFactory scopeFactory,
            ILogger<DailyAttendanceSessionJob> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public async Task CreateSessionsForToday()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            // Weekends: skip entirely
            if (today.DayOfWeek == DayOfWeek.Saturday || today.DayOfWeek == DayOfWeek.Sunday)
            {
                _logger.LogInformation("Weekend ({Day}) - skipping attendance session creation.", today.DayOfWeek);
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ReadWriteSchoolPilotContext>();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // Only schools with both current term + current session configured
            var schools = await context.Schools
                .Where(s => s.CurrentTerm != null && s.CurrentSessions != null)
                .Select(s => new { s.Id, s.AccountId })
                .ToListAsync();

            _logger.LogInformation(
                "Daily attendance session job: {Count} school(s) with current term & session configured.",
                schools.Count);

            var created = 0;
            var skipped = 0;
            var failed = 0;

            foreach (var school in schools)
            {
                var classes = await context.Classes
                    .Where(c => c.AccountId == school.AccountId && c.SchoolId == school.Id)
                    .Select(c => c.Id)
                    .ToListAsync();

                foreach (var classId in classes)
                {
                    try
                    {
                        // Skip if session already exists for (account, class, date) — idempotency
                        var exists = await context.AttendanceSessions.AnyAsync(s =>
                            s.AccountId == school.AccountId &&
                            s.ClassId == classId &&
                            s.AttendanceDate == today);

                        if (exists)
                        {
                            skipped++;
                            continue;
                        }

                        var result = await mediator.Send(new CreateAttendanceSession.Request
                        {
                            AccountId = school.AccountId,
                            ClassId = classId,
                            AttendanceDate = today,
                            UserId = Guid.Empty,
                        });

                        if (result.Status == System.Net.HttpStatusCode.Created ||
                            (int)result.Status == 200 ||
                            (int)result.Status == 201)
                        {
                            created++;
                        }
                        else
                        {
                            failed++;
                            _logger.LogWarning(
                                "Failed to create session for class {ClassId}: {Message}",
                                classId, result.Message);
                        }
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        _logger.LogError(ex, "Error creating session for class {ClassId}", classId);
                    }
                }
            }

            _logger.LogInformation(
                "Daily attendance session job done. Created: {Created}, Skipped: {Skipped}, Failed: {Failed}.",
                created, skipped, failed);
        }
    }
}