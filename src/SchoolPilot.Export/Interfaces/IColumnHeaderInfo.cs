

using FastMember;
using NLog.Filters;
using SchoolPilot.Export.Attributes;
using SchoolPilot.Export.Enums;

namespace SchoolPilot.Export.Interfaces
{
    public interface IColumnHeaderInfo
    {
        /// <summary>
        ///     One based index of the order of the columns
        /// </summary>
        int Index { get; set; }

        string Title { get; set; }

        /// <summary>
        /// A non bold title for a header, which will be placed above the title.
        /// Will only work in excel files and not CSV.
        /// </summary>
        string SubTitle { get; set; }

        HorizontalAlignment HeaderHorizontalAlignment { get; set; }

        HorizontalAlignment DataHorizontalAlignment { get; set; }

        double Width { get; set; }

        /// <summary>
        /// Format to be set on a cell in excel, to let excel handle formatting.
        /// </summary>
        string DataFormat { get; set; }

        Dictionary<AggregateType, string> AggregateDataFormats { get; set; }

        TypeAccessor Accessor { get; set; }

        TypeAccessor SecondaryAccessor { get; set; }

        string PropertyName { get; set; }

        Type PropertyType { get; set; }

        Func<IColumnHeaderInfo, object, object, object> Converter { set; }

        /// <summary>
        /// Format to be used if the value in the column needs to be ToStringed
        /// </summary>
        string StringFormat { get; set; }

        AggregateType Aggregate { get; set; }

        object GetColumnValue(object obj);

        string GetTitle(IFilter reportFilter);

        TypeAccessor FilterAccessor { get; set; }

        string Format(object obj);

        ColumnHeaderType Type { get; set; }

        /// <summary>
        /// The property name in the filter that will control if this column will be shown or hidden
        /// in an export.
        /// The filter containing the property for this is due to not being able to pass a func/
        /// in a 
        /// </summary>
        string VisibilityFilterPropertyName { get; set; }

        bool IncludeColumn(IFilter reportFilter, bool excludeNested);

        string[] AggregateFilterParameters { get; set; }

        string[] AggregateGroupParameters { get; set; }

        ExportHyperlinkHeaderAttribute HyperlinkHeader { get; set; }

        string GetAggregateDataFormat(AggregateType aggregateType);
    }

    public enum ColumnHeaderType
    {
        Normal,
        Dynamic,
        Conditional,
        Nested
    }
}
