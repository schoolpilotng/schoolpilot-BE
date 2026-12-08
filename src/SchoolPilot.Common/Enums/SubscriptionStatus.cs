

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum SubscriptionStatus
    {
        [Description("Trial")]
        Trial = 1,

        [Description("Active")]
        Active = 2,

        [Description("Expired")]
        Expired = 3,

        [Description("Suspended")]
        Suspended = 4,
    }
}
