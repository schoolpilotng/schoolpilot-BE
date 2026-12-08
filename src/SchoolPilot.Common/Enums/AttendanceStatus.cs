

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum AttendanceStatus
    {
        [Description("Present")]
        Present = 1,

        [Description("Absent")]
        Absent = 2,
    }
}
