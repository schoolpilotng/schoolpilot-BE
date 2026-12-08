

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Students
{
    public class StudentAssessmentScore : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        [ForeignKey("StudentScore")]
        public Guid StudentScoreId { get; set; }

        public virtual StudentScore StudentScore { get; set; }

        [ForeignKey("SubjectAssessment")]
        public Guid SubjectAssessmentId { get; set; }

        public virtual SubjectAssessment SubjectAssessment { get; set; }

        public decimal? Score { get; set; }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentAssessmentScore>()
            .HasIndex(x => new
            {
                x.StudentScoreId,
                x.SubjectAssessmentId
            })
            .IsUnique();

        }
    }
}
