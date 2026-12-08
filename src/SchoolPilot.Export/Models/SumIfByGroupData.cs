

namespace SchoolPilot.Export.Models
{
    public class SumIfByGroupData
    {
        public SumIfByGroupData(int targetIndex, object targetValue, Type targetType, string columnTitle)
        {
            TargetIndex = targetIndex;
            TargetValue = targetValue;
            TargetType = targetType;
            ColumnTitle = columnTitle;
        }

        public int TargetIndex { get; set; }

        public object TargetValue { get; set; }

        public Type TargetType { get; set; }

        public string ColumnTitle { get; set; }

        /// <summary>
        /// If the name in the group should be different than the column value.
        /// Currently used for boolean columns, to give the column header value or nothing instead of Yes/No
        /// </summary>
        /// <param name="hideFalse">If a target value is a false bool value, don't show it in the group display name.
        /// This would need to be turned off if the groups were only on a bool column, as then one would be blank.</param>
        /// <returns></returns>
        public string DisplayValue(bool hideFalse = true)
        {
            if (TargetType == typeof(bool))
            {
                return Convert.ToBoolean(TargetValue)
                    ? ColumnTitle
                    : hideFalse
                        ? string.Empty
                        : "Not " + ColumnTitle;
            }

            return TargetValue.ToString();
        }
    }
}
