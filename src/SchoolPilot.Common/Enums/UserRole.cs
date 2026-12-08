using SchoolPilot.Common.Attributes;
using System.ComponentModel;

namespace SchoolPilot.Common.Enums
{
    public enum UserRole
    {
        [ExcludeEnumValue]
        None = 0,
        [Description("Administrator")]
        Admin = 1,
        [Description("Teacher")]
        Teacher = 2,
        [Description("Parent")]
        Parent = 3,
        [ExcludeEnumValue]
        [Description("Super Admin")]
        SuperAdmin = 10,
    } 
}