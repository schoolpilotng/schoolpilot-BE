

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum AttendanceSessionStatus
    {
        [Description("Draft")]
        Draft = 1,

        [Description("Active")]
        Active = 2,

        [Description("Completed")]
        Completed = 3,

        [Description("Cancelled")]
        Cancelled = 4
    }
}
