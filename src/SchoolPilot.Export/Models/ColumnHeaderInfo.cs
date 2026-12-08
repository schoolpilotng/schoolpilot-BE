

using FastMember;
using SchoolPilot.Export.Attributes;
using SchoolPilot.Export.Enums;
using SchoolPilot.Export.Interfaces;

namespace SchoolPilot.Export.Models
{
    public class ColumnHeaderInfo : IColumnHeaderInfo
    {
        public ColumnHeaderInfo(string propertyName)
        {
            PropertyName = propertyName;
            _isNested = PropertyName.Contains(".");
            if (_isNested)
            {
                _propertyNames = PropertyName.Split('.');
            }
        }

        /// <summary>
        ///     Whether the property is nested in an object. Do this upfront, instead of checking each time.
        /// </summary>
        private readonly bool _isNested;

        /// <summary>
        ///     The properties of the object in the nested tree.
        /// </summary>
        private readonly string[] _propertyNames;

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

        public string Format(object obj)
        {
            var format = "{0:" + StringFormat + "}";
            var value = GetColumnValue(obj);
            return string.Format(format, value);
        }

        public ColumnHeaderType Type { get; set; } = ColumnHeaderType.Normal;

        public string VisibilityFilterPropertyName { get; set; }

        /// <summary>
        ///     Accessor for the filter used for the report, so that dynamic headers can incorporate filter values into the title.
        /// </summary>
        public TypeAccessor FilterAccessor { get; set; }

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

        public object GetColumnValue(object obj)
        {
            object value;
            if (_isNested)
            {
                var topLevelValue = Accessor[obj, _propertyNames[0]];
                value = SecondaryAccessor[topLevelValue, _propertyNames[1]] ?? string.Empty;
            }
            else
            {
                value = Accessor[obj, PropertyName] ?? string.Empty;
            }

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

    public class DynamicColumnHeaderInfo : IColumnHeaderInfo
    {
        public DynamicColumnHeaderInfo(string propertyName)
        {
            PropertyName = propertyName;
            _isNested = PropertyName.Contains(".");
            if (_isNested)
            {
                _propertyNames = PropertyName.Split('.');
            }
        }

        /// <summary>
        ///     Whether the property is nested in an object. Do this upfront, instead of checking each time.
        /// </summary>
        private readonly bool _isNested;

        /// <summary>
        ///     The properties of the object in the nested tree.
        /// </summary>
        private readonly string[] _propertyNames;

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

        public AggregateType Aggregate { get; set; }

        public TypeAccessor Accessor { get; set; }

        /// <summary>
        ///     Used for accessing properties in a nested object
        /// </summary>
        public TypeAccessor SecondaryAccessor { get; set; }

        public string PropertyName { get; set; }

        public Type PropertyType { get; set; }

        public Func<IColumnHeaderInfo, object, object, object> Converter { private get; set; }

        public string[] FilterPropertyNames { get; set; }

        public ExportHyperlinkHeaderAttribute HyperlinkHeader { get; set; }

        public string GetTitle(IFilter reportFilter)
        {
            if (reportFilter == null)
            {
                return Title;
            }

            var parameters = FilterPropertyNames.Select(s => FilterAccessor[reportFilter, s]).ToArray();
            return string.Format(Title, parameters);
        }

        public TypeAccessor FilterAccessor { get; set; }

        public string Format(object obj)
        {
            var format = "{0:" + StringFormat + "}";
            var value = GetColumnValue(obj);
            return string.Format(format, value);
        }

        public ColumnHeaderType Type { get; set; } = ColumnHeaderType.Dynamic;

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

        public object GetColumnValue(object obj)
        {
            object value;
            if (_isNested)
            {
                var topLevelValue = Accessor[obj, _propertyNames[0]];
                value = SecondaryAccessor[topLevelValue, _propertyNames[1]] ?? string.Empty;
            }
            else
            {
                value = Accessor[obj, PropertyName] ?? string.Empty;
            }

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
