

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel;

namespace SchoolPilot.Data.Entities.Schools
{
    public class ClassSubject : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid ClassRoomId { get; set; }

        public AcademicSubjects Subject { get; set; }
        public SubjectAssignmentType SubjectType { get; set; }

        public StreamType? ApplicableStream { get; set; }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ClassSubject>()
                .HasIndex(x => new { x.AccountId, x.ClassRoomId, x.Subject, x.ApplicableStream })
                .IsUnique();
        }
    }

    public enum SubjectAssignmentType
    {
        [Description("Core Subject (All Students)")]
        Core = 1,

        [Description("Elective Subject")]
        Elective = 2
    }
}
