

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class AttendanceClassSetting : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        [Required]
        public Guid SchoolId { get; set; }

        [Required]
        public Guid AccountId { get; set; }

        [Required]
        public Guid ClassId { get; set; }

        public int DefaultPeriodsPerDay { get; set; } = 6;

        public TimeSpan StartTime { get; set; } = new TimeSpan(8, 0, 0);

        public TimeSpan EndTime { get; set; } = new TimeSpan(15, 0, 0);

        public int LateThresholdMinutes { get; set; } = 15;

        public int AbsentThresholdMinutes { get; set; } = 30;

        public bool AutoMarkAbsent { get; set; } = false;

        public bool AllowStudentExcuse { get; set; } = false;

        public bool RequireParentNotification { get; set; } = true;

        public bool SendSMSOnAbsence { get; set; } = true;

        public bool SendEmailOnAbsence { get; set; } = true;

        public bool RequireReasonForAbsence { get; set; } = true;
        public DateTime? CreatedOn { get; set; }
        public Guid? ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AttendanceClassSetting>()
                .HasIndex(x => new
                {
                    x.AccountId,
                    x.SchoolId,
                    x.ClassId,
                })
                .HasDatabaseName("UIX_AttendanceClassSettings_Account_School_Class")
                .IsUnique();
        }
    }
}
