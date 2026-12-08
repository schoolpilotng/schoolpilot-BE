

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities
{
    public class SupportAndFeedback : ModeledEntity, IEntity, IAuditable, IAccountScope, IArchivable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }   
        public Guid SubmittedByUserId { get; set; }
        public Guid? SubmittedByAffiliationId { get; set; }

        public FeedbackAndSupport Type { get; set; }
        public FeedbackStatus Status { get; set; }

        [MaxLength(200)]
        public string Title { get; set; }

        [MaxLength(4000)]
        public string Description { get; set; }

        [MaxLength(500)]
        public string? PageUrl { get; set; }

        [MaxLength(50)]
        public string? Severity { get; set; }

        [MaxLength(4000)]
        public string? InternalNotes { get; set; }

        [MaxLength(4000)]
        public string? PublicReply { get; set; }

        public Guid? ResolvedByUserId { get; set; }
        public DateTime? ResolvedOn { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SupportAndFeedback>()
                .AddIndex(b => b.HasIndex(x => x.AccountId))
                .AddIndex(b => b.HasIndex(x => x.SubmittedByUserId))
                .AddIndex(b => b.HasIndex(x => x.Status))
                .AddIndex(b => b.HasIndex(x => x.Type))
                .AddIndex(b => b.HasIndex(x => x.IsDeprecated))
                // Common: super admin inbox — list newest first, scoped by status.
                .AddIndex(b => b.HasIndex(x => new { x.Status, x.CreatedOn }))
                // Common: "my feedback" — user's own rows.
                .AddIndex(b => b.HasIndex(x => new { x.SubmittedByUserId, x.CreatedOn }));
        }
    }

    public enum FeedbackStatus
    {
        New = 1,
        Acknowledged = 2,
        InProgress = 3,
        Resolved = 4,
        WontFix = 5,
    }
}
