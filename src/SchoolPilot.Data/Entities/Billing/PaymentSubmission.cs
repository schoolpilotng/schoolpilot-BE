

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Billing
{
    public class PaymentSubmission : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid SchoolId { get; set; }

        public string ReferenceCode { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public SubscriptionPlan Plan { get; set; }

        public string? BankReference { get; set; }

        public string? Note { get; set; }

        public Guid? ProofAssetId { get; set; }

        public PaymentSubmissionStatus Status { get; set; }

        public Guid? ReviewedByUserId { get; set; }
        public DateTime? ReviewedOn { get; set; }
        public string? ReviewerNote { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PaymentSubmission>()
                .AddIndex(builder => builder
                    .HasIndex(s => s.AccountId))
                .AddIndex(builder => builder
                    .HasIndex(s => s.Status))
                .AddIndex(builder => builder
                    .HasIndex(s => new { s.Status, s.CreatedOn }))
                .AddIndex(builder => builder
                    .HasIndex(s => new { s.AccountId, s.ReferenceCode, s.Status }))
                .AddIndex(builder => builder
                    .HasIndex(s => s.ProofAssetId))
                .AddIndex(builder => builder
                    .HasIndex(s => s.ReviewedByUserId));
        }
    }
}
