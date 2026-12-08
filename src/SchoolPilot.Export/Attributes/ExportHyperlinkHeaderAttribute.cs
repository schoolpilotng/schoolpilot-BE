

using Microsoft.VisualBasic;
using SchoolPilot.Export.Enums;

namespace SchoolPilot.Export.Attributes
{
    public class ExportHyperlinkHeaderAttribute : Attribute
    {
        public ExportHyperlinkHeaderAttribute(string baseKey, CellType cellType, bool isDataSource, bool isSheetDependent = false)
        {
            BaseKey = baseKey;
            CellType = cellType;
            IsDataSource = isDataSource;
            IsSheetDependent = isSheetDependent;
        }

        /// <summary>
        /// A unique value that is used to match a Source and Destination field
        /// </summary>
        public string BaseKey { get; set; }

        public CellType CellType { get; set; }

        /// <summary>
        /// Field name references that will be suffixed to the Key when RowData is one of the types.
        /// </summary>
        public string[] ColumnReference { get; set; }

        /// <summary>
        /// Used on receiving fields that are looking for an aggregate source.
        /// Should not be used on fields that are aggregates themselves, as that would cause the aggregate type of both to be added. If an aggregate is linking to another, they logically should be the same type.
        /// </summary>
        public AggregateType? DataSourceAggregateType { get; set; }

        /// <summary>
        /// If true, this is the source that a hyperlink will point to. If false, this is the receiver that will get the hyperlink
        /// </summary>
        public bool IsDataSource { get; set; }

        /// <summary>
        /// If the data source is on multiple sheets that the receiver can target with a data reference.
        /// Example: Each location gets a sheet and has a Total and there is a summary sheet with each location's Total.
        /// </summary>
        public bool IsSheetDependent { get; set; }

        /// <summary>
        /// If this field needing a hyperlink is dependent on another columns. This is the name of the other column, which should be a boolean.
        /// </summary>
        public string DependencyColumnReference { get; set; }
    }
}
