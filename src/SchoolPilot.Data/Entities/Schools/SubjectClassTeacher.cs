

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Schools
{
    public class SubjectClassTeacher : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid SubjectId { get; set; }

        [ForeignKey("Classes")]
        public Guid ClassId { get; set; }

        public virtual ClassRoom Classes { get; set; }

        [ForeignKey("UserAffiliations")]
        public Guid UserAffiliationId { get; set; }

        public virtual UserAffiliation UserAffiliations { get; set; }

        public int FullMarkObtainable { get; set; }
        public int PassMark { get; set; }
        public bool IsPrerequisiteToPass { get; set; }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SubjectClassTeacher>()
                .AddIndex(builder => builder
                .HasIndex(inquiry => inquiry.AccountId)
                )
                .AddIndex(builder => builder
                .HasIndex(sub => sub.SubjectId));
        }
    }
}
