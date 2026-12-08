

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class AttendanceMonthSummary : ModeledEntity, IEntity, IAccountScope, IAuditable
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
        public int Month { get; set; }

        [Required]
        public int Year { get; set; }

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
            modelBuilder.Entity<AttendanceMonthSummary>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.ClassId,
                    x.Term,
                    x.Session,
                    x.Month,
                    x.Year
                })
                .HasDatabaseName("UIX_AttendanceMonthSummary_Account_School_Class_Term_Session_Month_Year")
                .IsUnique();

            modelBuilder.Entity<AttendanceMonthSummary>()
               .HasIndex(x => new
               {
                   x.AccountId,
                   x.SchoolId,
                   x.ClassId,
                   x.Term,
                   x.Session
               })
               .HasDatabaseName("IX_AttendanceMonthSummary_Account_School_Class_Term_Session");
        }
    }
}
