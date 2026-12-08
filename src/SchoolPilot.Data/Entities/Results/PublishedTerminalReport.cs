using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Results
{
    public class PublishedTerminalReport : ModeledEntity, IEntity, IAccountScope, IArchivable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }
        public Guid SchoolId { get; set; }
        public Guid ClassId { get; set; }
        public Guid StudentId { get; set; }

        public SchoolSessions SchoolSession { get; set; }
        public SchoolTerms SchoolTerm { get; set; }

        public int Version { get; set; }
        public DateTime PublishedAt { get; set; }
        public Guid PublishedByUserId { get; set; }

        public DateTime? UnpublishedAt { get; set; }
        public Guid? UnpublishedByUserId { get; set; }
        public string? UnpublishReason { get; set; }

        public string SnapshotJson { get; set; } = "";

        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PublishedTerminalReport>(e =>
            {
                e.ToTable("PublishedTerminalReports");
                e.HasKey(x => x.Id);

                e.Property(x => x.SnapshotJson)
                    .HasColumnType("jsonb");

                e.Property(x => x.UnpublishReason)
                    .HasMaxLength(500);

                e.HasIndex(x => new { x.AccountId, x.StudentId, x.SchoolSession, x.SchoolTerm, x.Version })
                    .IsUnique();

                e.HasIndex(x => new { x.AccountId, x.StudentId, x.SchoolSession, x.SchoolTerm, x.IsDeprecated });

                e.HasIndex(x => new { x.AccountId, x.ClassId, x.SchoolSession, x.SchoolTerm, x.IsDeprecated });
            });
        }
    }
}