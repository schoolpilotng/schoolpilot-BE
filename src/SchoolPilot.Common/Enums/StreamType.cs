

using SchoolPilot.Common.Attributes;
using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum StreamType
    {
        [ExcludeEnumValue]
        None = 0,
        [Description("Science")]
        Science = 1,
        [Description("Arts")]
        Arts = 2,
        [Description("Commercial")]
        Commercial = 3,
    }
}
