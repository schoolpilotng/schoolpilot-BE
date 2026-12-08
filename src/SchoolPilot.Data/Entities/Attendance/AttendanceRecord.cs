

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Attendance
{
    public class AttendanceRecord : ModeledEntity, IEntity, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AttendanceSessionId { get; set; }

        public Guid StudentId { get; set; }

        [Required]
        public AttendanceStatus Status { get; set; }

        public Guid CreatedBy { get; set; }
        public DateTime? CreatedOn { get; set; }
        public Guid? ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AttendanceRecord>()
                .HasIndex(x => new
                {
                    x.AttendanceSessionId,
                    x.StudentId
                })
                .HasDatabaseName("UIX_AttendanceRecords_SessionId_StudentId")
                .IsUnique();

            modelBuilder.Entity<AttendanceRecord>()
                .HasIndex(x => x.StudentId)
                .HasDatabaseName("IX_AttendanceRecords_StudentId");
        }
    }
}
