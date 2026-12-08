
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class AttendanceSummary : ModeledEntity, IEntity, IAccountScope
    {
        public Guid Id { get; set; }

        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public Guid AccountId { get; set; }

        [Required]
        public Guid ClassId { get; set; }

        [Required]
        public Guid AttendanceSessionId { get; set; }

        [Required]
        public SchoolTerms Term { get; set; }

        [Required]
        public SchoolSessions Session { get; set; }

        [Required]
        public DateOnly AttendanceDate { get; set; }

        public int TotalStudents { get; set; }

        public int PresentCount { get; set; }

        public int AbsentCount { get; set; }

        [Precision(5, 2)]
        public decimal AttendanceRate { get; set; }

        [Precision(5, 2)]
        public decimal AbsenteeRate { get; set; }

        public DateTime LastUpdated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AttendanceSummary>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.ClassId,
                    x.Term,
                    x.Session,
                    x.AttendanceDate,
                })
                .HasDatabaseName("UIX_AttendanceSummaries_Account_School_Student_Class_Term_Session")
                .IsUnique();

            modelBuilder.Entity<AttendanceSummary>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.ClassId,
                    x.Term,
                    x.Session
                })
                .HasDatabaseName("IX_AttendanceSummaries_Account_School_Class_Term_Session");
        }
    }
}
