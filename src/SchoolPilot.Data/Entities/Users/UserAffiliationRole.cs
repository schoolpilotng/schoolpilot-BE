using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;


namespace SchoolPilot.Data.Entities.Users
{
    public class UserAffiliationRole : ModeledEntity, IEntity
    {
        public Guid Id { get; set; }

        [Required]
        [ForeignKey("UserAffiliation")]
        public Guid UserAffiliationId { get; set; }
        public virtual UserAffiliation UserAffiliation { get; set; }

        [Required]
        public UserRole Role { get; set; }

        public Guid? TeacherId { get; set; }
        public Guid? ParentId { get; set; }

        public bool IsDefault { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserAffiliationRole>()
                .HasIndex(r => new { r.UserAffiliationId, r.Role })
                .IsUnique();
        }
    }
}
