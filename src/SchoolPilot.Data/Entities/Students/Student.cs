

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Attributes;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Students
{
    public class Student : ModeledEntity, IEntity, IAccountScope, IAuditable, IArchivable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid SchoolId { get; set; }
        public Guid SchoolLocationId { get; set; }
        public string FirstName { get; set; }

        public string StudentUniqueId { get; set; }

        public DateTime DateOfBirth { get; set; }
        public string LastName { get; set; }
        public Gender Gender { get; set; }

        public StreamType? SeniorClassStream { get; set; }

        [ForeignKey("StudentClassRoom")]
        public Guid ClassRoomId { get; set; }

        public Nationality Nationality { get; set; }

        [ForeignKey("StudentAddress")]
        public Guid? StudentAddress_Id { get; set; }

        public virtual Address StudentAddress { get; set; }

        public virtual ClassRoom StudentClassRoom { get; set; }

        public Guid? GuardianId { get; set; }

        public GuardianStudentRelationship GuardianRelationship { get; set; }

        public StudentStatus Status { get; set; }

        public StudentMiscFlag Flag { get; set; }

        public ReligiousSubjects ReligiousSubject { get; set; }
        public LanguageSubjects LanguageSubject { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }
        public Guid? PhotoAssetId { get; set; }

        public virtual ICollection<StudentClassHistory> ClassHistory { get; set; } = new List<StudentClassHistory>();

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Student>()
                .AddIndex(builder => builder
                    .HasIndex(user => user.AccountId))
                .AddIndex(builder => builder
                    .HasIndex(user => user.SchoolId));
        }
    }

    [Flags]
    public enum StudentMiscFlag
    {
        None = 0,
        [Description("On-Probation")]
        IsOnProbation = 1 << 0,

        // Fees & Financial
        [Description("Has Outstanding Fee")]
        HasOutstandingFees = 1 << 1,
        [Description("On-SchoolarShip")]
        IsScholarshipHolder = 1 << 2,
        [Description("Fee-Exempt")]
        IsFeeExempt = 1 << 3, 

        // Health & Special Needs
        [Description("Has Medical Condition")]
        HasMedicalCondition = 1 << 4,
        [Description("Has Disability")]
        HasDisability = 1 << 11,
        [Description("Pending-Immunization")]
        IsImmunizationPending = 1 << 5,

        // Administrative / Misc
        [Description("Boading Student")]
        IsBoardingStudent = 1 << 6,
        [Description("Day Student")]
        IsDayStudent = 1 << 7,
        [Description("Prefect")]
        IsPrefect = 1 << 8,
        [Description("Exchange Student")]
        IsExchangeStudent = 1 << 9,
        [Description("Alumus")]
        IsAlumni = 1 << 10 
    }

    public enum ReligiousSubjects
    {
        [ExcludeEnumValue]
        None,
        [Description("C.R.S")]
        CRS,
        [Description("I.R.S")]
        IRS,
    }
    public enum LanguageSubjects
    {
        [ExcludeEnumValue]
        None,
        [Description("IGBO")]
        IGBO,
        [Description("HAUSA")]
        HAUSA,
        [Description("YORUBA")]
        YORUBA
    }
}
