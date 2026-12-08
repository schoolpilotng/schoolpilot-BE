

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Billing
{
    public class SchoolSubscription : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid SchoolId { get; set; }

        public SubscriptionPlan Plan { get; set; }
        public SubscriptionStatus Status { get; set; }
        public BillingCycle BillingCycle { get; set; }

        public DateTime TrialEndsOn { get; set; }
        public DateTime? PaidUntil { get; set; }
        public DateTime? LastPaymentOn { get; set; }
        public decimal? LastPaymentAmount { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SchoolSubscription>()
                .AddIndex(builder => builder
                    .HasIndex(s => s.AccountId)
                    .IsUnique())
                .AddIndex(builder => builder
                    .HasIndex(s => s.SchoolId))
                .AddIndex(builder => builder
                    .HasIndex(s => new { s.Status, s.TrialEndsOn }))
                .AddIndex(builder => builder
                    .HasIndex(s => new { s.Status, s.PaidUntil }));
        }
    }
}
