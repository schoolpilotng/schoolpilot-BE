

using System.ComponentModel;
using SchoolPilot.Common.Attributes;

namespace SchoolPilot.Common.Enums
{
    public enum TimeZones
    {
        [Description("(GMT+10:00) Guam, Northern Mariana Islands")]
        [TimeZone("Pacific/Guam")]
        WestPacificStandardTime = 1,
        [Description("(GMT-10:00) American Samoa")]
        [TimeZone("Pacific/Pago_Pago")]
        SamoaStandardTime = 2,
        [Description("(GMT-10:00) Hawaii")]
        [TimeZone("Pacific/Honolulu")]
        HawaiianStandardTime = 3,
        [Description("(GMT-09:00) Alaskan")]
        [TimeZone("America/Anchorage")]
        AlaskanStandardTime = 4,
        [Description("(GMT-07:00) Pacific Time")]
        [TimeZone("America/Los_Angeles")]
        PacificStandardTime = 5,
        [Description("(GMT-06:00) Mountain Time")]
        [TimeZone("America/Denver")]
        MountainStandardTime = 6,
        [Description("(GMT-06:00) Arizona")]
        [TimeZone("America/Phoenix")]
        USMountainStandardTime = 7,
        [Description("(GMT-05:00) Central Time")]
        [TimeZone("America/Chicago")]
        CentralStandardTime = 8,
        [Description("(GMT-04:00) Eastern Time")]
        [TimeZone("America/New_York")]
        EasternStandardTime = 9,
        [Description("(GMT-04:00) Puerto Rico, U.S. Virgin Islands")]
        [TimeZone("America/Puerto_Rico")]
        AtlanticStandardTime = 10
    }
}
