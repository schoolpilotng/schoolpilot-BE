

using SchoolPilot.Common.Attributes;

namespace SchoolPilot.Data.Interfaces
{
    public interface IAccountScope
    {
        [RequireNonDefault]
        Guid AccountId { get; set; }
    }
}
