

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class StudentTermAttendanceSummary : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public Guid AccountId { get; set; }

        [Required]
        public Guid StudentId { get; set; }

        [Required]
        public Guid ClassId { get; set; }

        [Required]
        public SchoolTerms Term { get; set; }

        [Required]
        public SchoolSessions Session { get; set; }
        public int TotalDaysPresent { get; set; }
        public int TotalDaysAbsent { get; set; }
        public int TotalSessions { get; set; }

        [Precision(5, 2)]
        public decimal AttendancePercentage { get; set; }

        [Precision(5, 2)]
        public decimal AbsenteePercentage { get; set; }

        public DateTime LastUpdated { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentTermAttendanceSummary>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.StudentId,
                    x.Term,
                    x.Session
                })
                .HasDatabaseName("UIX_StudentTermAttendanceSummary_Account_School_Student_Term_Session")
                .IsUnique();

            modelBuilder.Entity<StudentTermAttendanceSummary>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.ClassId,
                    x.Term,
                    x.Session
                })
                .HasDatabaseName("IX_StudentTermAttendanceSummary_Account_School_Class_Term_Session");
        }
    }
}
