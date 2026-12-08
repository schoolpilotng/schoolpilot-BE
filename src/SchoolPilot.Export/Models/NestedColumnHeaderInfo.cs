

using SchoolPilot.Export.Interfaces;

namespace SchoolPilot.Export.Models
{
    public class NestedColumnHeaderInfo : ColumnHeaderInfo
    {
        public NestedColumnHeaderInfo(string propertyName) : base(propertyName)
        {
            Type = ColumnHeaderType.Nested;
        }

        public IColumnHeaderInfo[] NestedColumns { get; set; }
    }
}
