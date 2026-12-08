

using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using SchoolPilot.Common.Enums;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Entities.Users;

namespace SchoolPilot.Data.Entities
{
    public class UserAffiliation : ModeledEntity, IEntity, IAuditable, IArchivable, IAccountScope
    {
        private const string UserIdAccountIndexName = "UIX_UserAffiliations_UserId_AccountId";

        public Guid Id { get; set; }

        public virtual User User { get; set; }

        [Required]
        [ForeignKey("User")]
        public Guid UserId { get; set; }

        public virtual Account Account { get; set; }

        [Required]
        [ForeignKey("Account")]
        public Guid AccountId { get; set; }

        public Guid? SchoolId { get; set; }
        public virtual BaseSchool School { get; set; }

        [MaxLength(254)]
        public string Email { get; set; }

        [MaxLength(100)]
        public string FirstName { get; set; }

        [MaxLength(100)]
        public string LastName { get; set; }

        public UserStatus Status { get; set; }

        public Gender? Gender { get; set; }

        [ForeignKey("MobilePhone")]
        public Guid? MobilePhone_Id { get; set; }

        public virtual PhoneNumber MobilePhone { get; set; }

        [ForeignKey("Address")]
        public Guid? Address_Id { get; set; }

        public virtual Address Address { get; set; }

        public Guid? ProfilePictureId { get; set; }


        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public bool IsDeprecated { get; set; }

        public virtual ICollection<UserAffiliationRole> Roles { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserAffiliation>()
                .AddIndex(builder => builder
                    .HasIndex(user => user.SchoolId)
                )
                .AddIndex(builder => builder
                    .HasIndex(user => user.Status)
                )
                .AddIndex(builder => builder
                    .HasIndex(user => new
                    {
                        user.UserId,
                        user.AccountId
                    })
                    .HasDatabaseName(UserIdAccountIndexName)
                    .IsUnique()
                )
                .AddIndex(b => b.HasIndex(x => x.ProfilePictureId))
                .AddIndex(builder => builder.HasIndex(user => user.AccountId))
                .AddIndex(builder => builder.HasIndex(user => user.Email));
        }
    }
}
