

using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum PaymentSubmissionStatus
    {
        [Description("Pending")]
        Pending = 1,

        [Description("Verified")]
        Verified = 2,

        [Description("Rejected")]
        Rejected = 3,
    }
}
