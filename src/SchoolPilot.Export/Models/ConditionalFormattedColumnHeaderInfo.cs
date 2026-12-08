

using FastMember;
using SchoolPilot.Export.Attributes;
using SchoolPilot.Export.Enums;
using SchoolPilot.Export.Interfaces;

namespace SchoolPilot.Export.Models
{
    public class ConditionalFormattedColumnHeaderInfo : IColumnHeaderInfo
    {
        public ConditionalFormattedColumnHeaderInfo(string propertyName)
        {
            PropertyName = propertyName;
        }

        public int Index { get; set; }

        public string Title { get; set; }

        public string SubTitle { get; set; }

        public string[] AggregateFilterParameters { get; set; }

        public string[] AggregateGroupParameters { get; set; }

        public HorizontalAlignment HeaderHorizontalAlignment { get; set; }

        public HorizontalAlignment DataHorizontalAlignment { get; set; }

        public double Width { get; set; }

        public string DataFormat { get; set; }

        public Dictionary<AggregateType, string> AggregateDataFormats { get; set; }

        public string StringFormat { get; set; }

        public string ConditionalDataFormat { get; set; }

        public string ConditionalStringFormat { get; set; }

        public AggregateType Aggregate { get; set; }

        public TypeAccessor Accessor { get; set; }

        /// <summary>
        ///     Used for accessing properties in a nested object
        /// </summary>
        public TypeAccessor SecondaryAccessor { get; set; }

        public string PropertyName { get; set; }

        public Type PropertyType { get; set; }

        public Func<IColumnHeaderInfo, object, object, object> Converter { private get; set; }

        public ExportHyperlinkHeaderAttribute HyperlinkHeader { get; set; }

        public string GetTitle(IFilter reportFilter)
        {
            return Title;
        }

        public string VisibilityFilterPropertyName { get; set; }

        public bool IncludeColumn(IFilter reportFilter, bool excludeNested)
        {
            //Nested columns are not to be included on the main row of columns,
            //since they are nested under the row above them without any column headers
            if (excludeNested && Type == ColumnHeaderType.Nested)
            {
                return false;
            }

            if (VisibilityFilterPropertyName == null)
            {
                return true;
            }

            return (bool)FilterAccessor[reportFilter, VisibilityFilterPropertyName];
        }

        public TypeAccessor FilterAccessor { get; set; }

        public string ConditionPropertyName { get; set; }

        public string Format(object obj)
        {
            var format = "{0:" + (TestCondition(obj) ? ConditionalStringFormat : StringFormat) + "}";
            var value = GetColumnValue(obj);
            return string.Format(format, value);
        }

        public string GetDataFormat(object obj)
        {
            return TestCondition(obj)
                ? ConditionalDataFormat
                : DataFormat;
        }

        public ColumnHeaderType Type { get; set; } = ColumnHeaderType.Conditional;

        public bool TestCondition(object obj)
        {
            if (ConditionPropertyName == null)
            {
                return false;
            }

            var condition = Accessor[obj, ConditionPropertyName];
            if (condition is bool result)
            {
                return result;
            }
            throw new InvalidOperationException($"Property in, ConditionPropertyName {ConditionPropertyName}, must be a boolean.");
        }

        public object GetColumnValue(object obj)
        {
            var value = Accessor[obj, PropertyName] ?? string.Empty;

            return Converter != null
                ? Converter(this, obj, value)
                : value;
        }

        public string GetAggregateDataFormat(AggregateType aggregateType)
        {
            if (AggregateDataFormats == null || !AggregateDataFormats.TryGetValue(aggregateType, out var format))
            {
                return DataFormat;
            }

            return format;
        }
    }
}
