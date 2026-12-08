

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Demo
{
    public class DemoRequest : ModeledEntity, IEntity, IAuditable
    {
        public Guid Id { get; set; }

        // ── Lead info ──
        public string SchoolName { get; set; } = default!;
        public string ContactName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string? Phone { get; set; }

        // ── Context about the school ──
        public SchoolCategory SchoolCategory { get; set; }
        public string SchoolSize { get; set; } = default!;
        public string? PreferredTime { get; set; }
        public string? Message { get; set; }

        // ── Status tracking (for the super admin) ──
        public DemoRequestStatus Status { get; set; } = DemoRequestStatus.New;
        public DateTime? ContactedOn { get; set; }
        public Guid? ContactedByUserId { get; set; }
        public string? AdminNotes { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DemoRequest>(e =>
            {
                e.HasIndex(x => x.CreatedOn);
                e.HasIndex(x => x.Status);
                e.HasIndex(x => x.Email);
            });
        }
    }

    public enum DemoRequestStatus
    {
        New = 0,
        Contacted = 1,
        DemoBooked = 2,
        Converted = 3,
        Declined = 4,
        Spam = 5,
    }
}
