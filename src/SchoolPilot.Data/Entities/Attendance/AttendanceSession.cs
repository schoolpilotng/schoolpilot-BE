
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class AttendanceSession : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public Guid AccountId { get; set; }

        [Required]
        public Guid ClassId { get; set; }

        public SchoolTerms Term { get; set; }

        public SchoolLevel Level { get; set; }

        public SchoolSessions Sessions { get; set; }

        [Required]
        public DateOnly AttendanceDate { get; set; }

        [Required]
        public AttendanceType Type { get; set; }

        [Required]
        public AttendanceSessionStatus Status { get; set; }

        public Guid CreatedBy { get; set; }

        public Guid? ModifiedBy { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        public virtual ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AttendanceSession>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.ClassId,
                    x.AttendanceDate
                })
                .HasDatabaseName("IX_AttendanceSessions_AccountId_SchoolId_ClassId_AttendanceDate")
                .IsUnique();

            modelBuilder.Entity<AttendanceSession>()
                .HasIndex(x => new
                {
                    x.ClassId,
                    x.Term,
                    x.Sessions
                })
                .HasDatabaseName("IX_AttendanceSessions_ClassId_SchoolTerm_SchoolSession");

            modelBuilder.Entity<AttendanceSession>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.AttendanceDate
                })
                .HasDatabaseName("IX_AttendanceSessions_AccountId_SchoolId_AttendanceDate");
        }
    }
}
