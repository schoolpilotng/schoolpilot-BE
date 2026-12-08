

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum BillingCycle
    {
        [Description("Per Term")]
        Term = 1,

        [Description("Per Year")]
        Year = 2,
    }
}
