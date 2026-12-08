

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum SubscriptionPlan
    {
        [Description("Starter (Up to 100 students)")]
        Starter = 1,

        [Description("Standard (101 – 400 students)")]
        Standard = 2,

        [Description("Premium (401 – 1000 students)")]
        Premium = 3,

        [Description("Enterprise (1000+ students)")]
        Enterprise = 4,
    }
}
