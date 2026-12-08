
using SchoolPilot.Common.Attributes;
using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum GuardianStudentRelationship
    {
        [ExcludeEnumValue]
        None = 0,
        [Description("Mother")]
        Mother = 1,

        [Description("Father")]
        Father = 2,

        [Description("Step Mother")]
        StepMother = 3,

        [Description("Step Father")]
        StepFather = 4,

        [Description("Guardian")]
        Guardian = 5,

        [Description("Grandparent")]
        Grandparent = 6,

        [Description("Grandmother")]
        Grandmother = 7,

        [Description("Grandfather")]
        Grandfather = 8,

        [Description("Sponsor")]
        Sponsor = 12,

        [Description("Other")]
        Other = 99,
    }
}
