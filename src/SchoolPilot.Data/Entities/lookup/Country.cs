

namespace SchoolPilot.Data.Entities.lookup
{
    public class Country
    {
        public Guid Id { get; set; }

        public string Code { get; set; }

        public string Name { get; set; }

        public string? Region { get; set; }

        public string? Subregion { get; set; }

        public string? PhoneCode { get; set; }

        public string? Currency { get; set; }
    }
}
