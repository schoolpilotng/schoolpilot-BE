

using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Schools
{
    public class SubjectAssessment : IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        [ForeignKey("Subject")]
        public AcademicSubjects Subject { get; set; }

        public AssessmentType Type { get; set; }

        public string Name { get; set; }

        public bool IsLocked { get; set; }

        public int Order { get; set; } 

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }
    }
}
