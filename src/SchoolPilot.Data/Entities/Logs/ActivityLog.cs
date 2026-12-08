

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Attributes;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Logs
{
    public class ActivityLog : ModeledEntity, IEntity, IAuditable, IAccountScope
    {
        private const string IdxDomainTypeEntityType = "IDX_DomainType_EntityType";
        private const string IdxAccountIdUserId = "IDX_AccountId_UserId";

        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid UserId { get; set; }
        public Guid DomainId { get; set; }
        public ActivityDomainType DomainType { get; set; }
        public Guid EntityId { get; set; }
        public ActivityEntityType EntityType { get; set; }
        public int ActionId { get; set; }

        private string _summary;

        [MaxLength(255)]
        public string Summary
        {
            get
            {
                if(_summary == null)
                {
                    _summary = EntityType.GetDescription() + "-" + EntityType.GetAttribute<ActivityEntityType, ActivityLogActionListAttribute>().ActionEnum.GetEnumNames()[ActionId - 1].SplitOnCamelCase();
                }

                return _summary;
            }
            set => _summary = value;
        }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        [MaxLength(254)]
        public string EntityName { get; set; }

        /// <summary>
        /// Json extra details if needed by the log
        /// </summary>
        public string? ExtraDetails { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ActivityLog>()
                .AddIndex(builder => builder
                    .HasIndex(log => log.EntityId)
                )
                .AddIndex(builder => builder
                    .HasIndex(log => log.CreatedOn)
                )
                .AddIndex(builder => builder
                    .HasIndex(log => new
                    {
                        log.AccountId,
                        log.UserId
                    })
                    .HasDatabaseName(IdxAccountIdUserId)
                )
                .AddIndex(builder => builder
                    .HasIndex(log => new
                    {
                        log.DomainType,
                        log.EntityType
                    })
                    .HasDatabaseName(IdxDomainTypeEntityType)
                )
                .Property(log => log.Summary)
                .HasField(nameof(_summary));
        }

    }

    public enum ActivityDomainType
    {
        School = 1,
        Student = 2,
        Teacher = 3,
        Class = 4,
        Subject = 5,
        Assignment = 6,
        Attendance = 7,
        Parent = 8,
        Payment = 9,
        User = 10,
    }

    public enum ActivityEntityType
    {
        [ActivityLogActionList(typeof(ActivityLogStudentAction))]
        [ActivityDomainType(Student, ActivityDomainType.Student)]
        Student = 1,

        [ActivityLogActionList(typeof(ActivityLogTeacherAction))]
        [ActivityDomainType(Teacher, ActivityDomainType.Teacher)]
        Teacher = 2,

        [ActivityLogActionList(typeof(ActivityLogCourseAction))]
        [ActivityDomainType(Subject, ActivityDomainType.Subject)]
        Subject = 3,

        [ActivityLogActionList(typeof(ActivityLogAssignmentAction))]
        [ActivityDomainType(Assignment, ActivityDomainType.Assignment)]
        Assignment = 4,

        [ActivityLogActionList(typeof(ActivityLogGradeAction))]
        [Description("Grade")]
        [ActivityDomainType(Grade, ActivityDomainType.Student)]
        Grade = 5,

        [ActivityLogActionList(typeof(ActivityLogUserAction))]
        [ActivityDomainType(User, ActivityDomainType.User)]
        User = 6,

        [ActivityLogActionList(typeof(ActivityLogClassAction))]
        [Description("Class")]
        [ActivityDomainType(Class, ActivityDomainType.Class)]
        Class = 7,

        [ActivityLogActionList(typeof(ActivityLogSchoolAction))]
        [Description("School")]
        [ActivityDomainType(School, ActivityDomainType.School)]
        School = 8,
    }

    public enum ActivityLogStudentAction
    {
        CreateStudent = 1,
        UpdateStudent = 2,
        SuspendStudent = 3,
        DeleteStudent = 4,
    }

    public enum ActivityLogTeacherAction
    {
        CreateTeacher = 1,
        UpdateTeacher,
        DeleteTeacher,
        SetTeacherToActive,
    }

    public enum ActivityLogAssignmentAction
    {
        Create = 1,
        Update = 2,
        Delete = 3,
        Submit = 4,
        Grade = 5, 
        Return = 6    
    }

    public enum ActivityLogCourseAction
    {
        CreateCourse = 1,
        Update = 2,
        Delete = 3,
        Submit = 4, 
        Grade = 5, 
        Return = 6 
    }

    public enum ActivityLogGradeAction
    {
        CreateGrade = 1,
        UpdateGrade = 2,
        DeleteGrade = 3,
        SubmitGrade = 4,
    }

    public enum ActivityLogUserAction
    {
        CreateUser = 1,
        UpdateUser,
        LoginUser,
        UpdatePermissions
    }

    public enum ActivityLogClassAction
    {
        CreateClass = 1,
        UpdateClass,
        DeleteCLass,
        AssignFormTeacher,
        AssignSubjects
    }

    public enum ActivityLogSubjectAction
    {
        CreateSubject = 1,
        UpdateSubject,
        DeleteSubject,
    }

    public enum ActivityLogSchoolAction
    {
        CreateSchool = 1,
        UpdateSchool = 2,
        DeleteSchool = 3,
        SuspendSchool = 4,
        ActivateSchool = 5
    }
}
