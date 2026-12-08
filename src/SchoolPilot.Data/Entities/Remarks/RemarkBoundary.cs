

namespace SchoolPilot.Data.Entities.Remarks
{
    public class RemarkBoundary
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid RemarkSystemId { get; set; }

        public decimal LowerBound { get; set; }
        public decimal UpperBound { get; set; }
        public string? Descriptor { get; set; }
    }
}
