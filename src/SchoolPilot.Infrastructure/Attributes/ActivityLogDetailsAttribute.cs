

using SchoolPilot.Data.Entities.Logs;

namespace SchoolPilot.Infrastructure.Attributes
{
    public class ActivityLogDetailsAttribute : Attribute
    {
        public string DisplayName { get; set; }

        public SubEntityType? SubEntityType { get; set; }

        public bool IsSingleField { get; set; }

        public bool IsHidden { get; set; }

        public string NullDefaultValue { get; set; }

        public ActivityLogDetailsAttribute()
        {
            IsHidden = true;
            IsSingleField = true;
        }

        public ActivityLogDetailsAttribute(string displayName)
        {
            DisplayName = displayName;
            IsSingleField = true;
        }

        public ActivityLogDetailsAttribute(int subEntityType, bool isSingleField = false, string displayName = null)
        {
            DisplayName = displayName;

            SubEntityType = (SubEntityType)subEntityType;
            IsSingleField = isSingleField;
        }
    }
}
