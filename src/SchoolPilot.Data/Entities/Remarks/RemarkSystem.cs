

namespace SchoolPilot.Data.Entities.Remarks
{
    public class RemarkSystem
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid ClassId { get; set; }

        public virtual ICollection<RemarkBoundary> RemarkBoundaries { get; set; } = new List<RemarkBoundary>();
    }
}
