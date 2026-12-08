

using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Assessment
{
    public class AssessmentTypeConfig : IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public AssessmentType AssessmentType { get; set; }

        public int MaxScore { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get;set; }
    }
}
