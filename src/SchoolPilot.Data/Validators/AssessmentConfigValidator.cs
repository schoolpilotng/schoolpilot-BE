

using SchoolPilot.Data.Entities.Assessment;

namespace SchoolPilot.Data.Validators
{
    public class AssessmentConfigValidator
    {
        public bool IsValid(IEnumerable<AssessmentTypeConfig> configs)
        {
            return configs.Sum(c => c.MaxScore) == 100;
        }

    }
}
