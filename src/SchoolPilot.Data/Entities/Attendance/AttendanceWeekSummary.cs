

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class AttendanceWeekSummary : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public Guid AccountId { get; set; }

        [Required]
        public Guid ClassId { get; set; }

        [Required]
        public SchoolTerms Term { get; set; }

        [Required]
        public SchoolSessions Session { get; set; }

        [Required]
        public int WeekNumber { get; set; }

        [Required]
        public DateOnly SchoolWeekStartDate { get; set; }

        [Required]
        public DateOnly SchoolWeekEndDate { get; set; }

        public int TotalStudents { get; set; }
        public int TotalDays { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }

        [Precision(5, 2)]
        public decimal AttendanceRate { get; set; }

        [Precision(5, 2)]
        public decimal AbsenteeRate { get; set; }

        public DateTime LastUpdated { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AttendanceWeekSummary>()
               .HasIndex(x => new
               {
                   x.AccountId,
                   x.SchoolId,
                   x.ClassId,
                   x.Term,
                   x.Session,
                   x.WeekNumber
               })
               .HasDatabaseName("UIX_AttendanceWeekSummary_Account_School_Class_Term_Session_Week")
               .IsUnique();

            modelBuilder.Entity<AttendanceWeekSummary>()
               .HasIndex(x => new
               {
                   x.AccountId,
                   x.SchoolId,
                   x.ClassId,
                   x.Term,
                   x.Session
               })
               .HasDatabaseName("IX_AttendanceWeekSummary_Account_School_Class_Term_Session");
        }
    }
}
