namespace SchoolPilot.Common.Configuration
{
    public sealed class HangfireSettings
    {
        public const string SectionName = "HangfireSettings";
        public string DailyAttendanceSessionCron { get; set; } = "0 0 * * *";
    }
}