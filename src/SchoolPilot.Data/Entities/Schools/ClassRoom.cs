

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Schools
{
    public class ClassRoom : ModeledEntity, IEntity, IAccountScope, IAuditable, IArchivable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid SchoolId { get; set; }

        [Required]
        [MaxLength(50)]
        public string ClassName { get; set; }

        public SchoolLevel ClassLevel { get; set; }

        public Guid? UserAffiliationId { get; set; }

        public DateTime? CreatedOn {  get; set; }

        public bool IsActive { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public bool IsDeprecated { get; set; }

        public virtual ICollection<SchoolSubjects> SchoolSubjects { get; set; } = new List<SchoolSubjects>();

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ClassRoom>()
                .AddIndex(builder => builder
                .HasIndex(inquiry => inquiry.AccountId)
                )
                .AddIndex(builder => builder
                .HasIndex(sub => sub.SchoolId));
        }
    }
}
