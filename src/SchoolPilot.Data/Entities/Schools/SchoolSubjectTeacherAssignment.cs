

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Schools
{
    public class SchoolSubjectTeacherAssignment : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }

        [Required]
        public Guid SchoolSubjectId { get; set; }

        [Required]
        public Guid StaffId { get; set; }

        public SchoolLevel? SpecificLevel { get; set; }

        [MaxLength(50)]
        public string? ClassName { get; set; }

        [MaxLength(20)]
        public string? AcademicYear { get; set; } 

        public bool IsPrimaryTeacher { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        public virtual SchoolSubjects SchoolSubject { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SchoolSubjectTeacherAssignment>()
                .AddIndex(builder => builder
                .HasIndex(x => x.AccountId))
                .AddIndex(builder => builder
                .HasIndex(x => x.SchoolSubjectId))
                .AddIndex(builder => builder
                .HasIndex(x => x.StaffId))
                .HasIndex(x => new { x.SchoolSubjectId, x.StaffId, x.ClassName, x.AcademicYear })
                .IsUnique();
        }
    }
}
