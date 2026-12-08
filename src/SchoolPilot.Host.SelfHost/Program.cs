using Hangfire;
using NLog;
using NLog.Web;
using SchoolPilot.Common.Configuration;
using SchoolPilot.Data.Context;
using SchoolPilot.Host.Hangfire;
using SchoolPilot.Host.SelfHost.ServiceRegistration;
using SchoolPilot.Infrastructure.Helpers;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Host.UseNLog();

ServiceConfiguration.ConfigureServices(builder.Services, builder.Configuration, builder.Environment);

var app = builder.Build();

var env = app.Services.GetRequiredService<IHostEnvironment>();
Console.WriteLine($"ContentRootPath: {env.ContentRootPath}");
Console.WriteLine($"BaseDirectory: {AppDomain.CurrentDomain.BaseDirectory}");

string[] pathsToCheck = new[]
{
    Path.Combine(env.ContentRootPath, "Templates", "Broadsheet.cshtml"),
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Broadsheet.cshtml"),
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "SchoolPilot.Print", "Templates", "Broadsheet.cshtml")
};

foreach (var path in pathsToCheck)
{
    Console.WriteLine($"Checking: {path} - Exists: {File.Exists(path)}");
}

PipelineConfiguration.ConfigurePipeline(app);

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    try
    {
        var context = services.GetRequiredService<ReadWriteSchoolPilotContext>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var passwordHasher = services.GetRequiredService<IPasswordHasher>();
        var logger = LogManager.GetCurrentClassLogger();
        await ServiceConfiguration.SeedRolesAsync(context);
        await ServiceConfiguration.SeedSuperAdminsAsync(context, configuration, passwordHasher, logger);

        var lookupContext = services.GetRequiredService<ReadWriteSchoolPilotLookupContext>();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding data.");
        throw;
    }
}

// ── Register the daily attendance session recurring job ──
var recurringJobManager = app.Services.GetRequiredService<IRecurringJobManager>();
var hangfireSettings = app.Configuration
    .GetSection(HangfireSettings.SectionName)
    .Get<HangfireSettings>() ?? new HangfireSettings();

recurringJobManager.AddOrUpdate<DailyAttendanceSessionJob>(
    "daily-attendance-session",
    job => job.CreateSessionsForToday(),
    hangfireSettings.DailyAttendanceSessionCron,
    new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("W. Central Africa Standard Time") });

Console.WriteLine($"[Hangfire] daily-attendance-session registered with cron '{hangfireSettings.DailyAttendanceSessionCron}'.");

app.Run();