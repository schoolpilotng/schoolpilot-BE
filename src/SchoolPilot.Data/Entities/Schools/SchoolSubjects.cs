

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Schools
{
    public class SchoolSubjects : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid SchoolId { get; set; }

        public AcademicSubjects Subject { get; set; }

        public int FullMarkObtanable { get; set; }
        public int PassMark { get; set; }
        public bool IsPrerequisiteToPass { get; set; }


        public DateTime? CreatedOn {  get; set; }

        public DateTime? ModifiedOn { get; set; }

        public virtual ICollection<SubjectAssessment> SubjectAssessments { get; set; } = new List<SubjectAssessment>();

        public virtual ICollection<ClassRoom> ClassRooms { get; set; } = new List<ClassRoom>();

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SchoolSubjects>()
                .AddIndex(builder => builder
                .HasIndex(inquiry => inquiry.AccountId)
                )
                .AddIndex(builder => builder
                .HasIndex(sub => sub.SchoolId));
        }
    }
}
