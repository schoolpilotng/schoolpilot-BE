

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Billing
{
    /// <summary>
    /// One unique code per school, used as the bank-transfer reference.
    /// Format: PREFIX-SHORTCODE-CHECK (e.g. SCH-ALPHA-7K2M)
    /// </summary>
    public class PaymentReference : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid SchoolId { get; set; }
        public string Code { get; set; } = string.Empty;
        public DateTime IssuedOn { get; set; }
        public DateTime? ExpiresOn { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PaymentReference>()
                .AddIndex(builder => builder
                    .HasIndex(r => r.Code)
                    .IsUnique())
                .AddIndex(builder => builder
                    .HasIndex(r => r.AccountId))
                .AddIndex(builder => builder
                    .HasIndex(r => r.SchoolId));
        }
    }
}
