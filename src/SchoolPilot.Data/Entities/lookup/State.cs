

namespace SchoolPilot.Data.Entities.lookup
{
    public class State
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public Guid CountryId { get; set; }
        public virtual Country Country { get; set; }

        public string? Region { get; set; }
        public bool IsNigerianState { get; set; }
    }
}
