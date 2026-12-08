using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Students
{
    public class StudentAffectiveSkill : ModeledEntity, IEntity, IAccountScope, IAuditable, IArchivable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        [ForeignKey("Student")]
        public Guid StudentId { get; set; }

        public virtual Student Student { get; set; }

        public ConductRating? Conduct { get; set; }
        public AttitudeRating? Attitude { get; set; }
        public InterestRating? Interest { get; set; }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentAffectiveSkill>()
                .HasIndex(x => new { x.AccountId, x.StudentId })
                .IsUnique();

            modelBuilder.Entity<StudentAffectiveSkill>()
                .HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}