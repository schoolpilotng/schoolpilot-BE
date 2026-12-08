

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Students
{
    public class StudentScore : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid StudentId { get; set; }

        public Guid SubjectId { get; set; }

        public Guid ClassId { get; set; }

        public SchoolSessions SchoolSession { get; set; }

        public SchoolTerms SchoolTerm { get; set; }

        public virtual ICollection<StudentAssessmentScore> AssessmentScores { get; set; }
        = new List<StudentAssessmentScore>();


        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get;set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentScore>()
            .HasIndex(x => new
            {
                x.AccountId,
                x.StudentId,
                x.ClassId,
                x.SubjectId,
                x.SchoolSession,
                x.SchoolTerm
            })
            .IsUnique();
        }
    }
}
