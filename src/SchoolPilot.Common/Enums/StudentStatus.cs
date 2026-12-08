

using SchoolPilot.Common.Attributes;
using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum StudentStatus
    {
        [ExcludeEnumValue]
        None = 0,
        [Description("Active")]
        Active,
        [Description("Graduated")]
        Graduated,
        [Description("Transferred")]
        Transferred,
        [Description("Withdrawn")]
        Withdrawn,
        [Description("Suspended")]
        Suspended,
        [Description("Expelled")]
        Expelled 
    }
}
