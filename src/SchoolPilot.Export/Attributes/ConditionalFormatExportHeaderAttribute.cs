

using SchoolPilot.Export.Enums;

namespace SchoolPilot.Export.Attributes
{
    public class ConditionalFormatExportHeaderAttribute : ExportHeaderAttribute
    {
        /// <summary>
        /// Customized formatting for cases in which
        /// ToString must be used against the cell, ie: exporting to csv
        /// </summary>
        public string StringFormat { get; }

        public string ConditionalStringFormat { get; }

        /// <summary>
        /// Customized formatting for class in which we are exporting to excel.
        /// This is done instead of ToString, as it maintains the ability to
        /// properly sort the data in the excel file.
        /// </summary>
        public string DataCellFormat { get; }

        public string ConditionalDataCellFormat { get; set; }

        public string ConditionalPropertyName { get; set; }


        /// <summary>
        /// Constructor for setting up a column with custom formatting
        /// </summary>
        /// <param name="header"></param>
        /// <param name="index"></param>
        /// <param name="stringFormat"></param>
        /// <param name="dataCellFormat"></param>
        
        public ConditionalFormatExportHeaderAttribute(string header, int index, 
            string stringFormat, string dataCellFormat) : base(header, ExportDataFormat.Custom)
        {
            StringFormat = stringFormat;
            DataCellFormat = dataCellFormat;
            Index = index;
        }

        /// <summary>
        /// Constructor for setting up a column with custom formatting
        /// </summary>
        /// <param name="header"></param>
        /// <param name="index"></param>
        /// <param name="stringFormat"></param>
        /// <param name="dataCellFormat"></param>
        /// <param name="conditionalStringFormat"></param>
        /// <param name="conditionalDataCellFormat"></param>
        /// <param name="conditionalPropertyName"></param>

        public ConditionalFormatExportHeaderAttribute(string header, int index,
            string stringFormat, string dataCellFormat, string conditionalStringFormat,
            string conditionalDataCellFormat, string conditionalPropertyName) : base(header, ExportDataFormat.Custom)
        {
            StringFormat = stringFormat;
            DataCellFormat = dataCellFormat;
            ConditionalStringFormat = conditionalStringFormat;
            ConditionalDataCellFormat = conditionalDataCellFormat;
            ConditionalPropertyName = conditionalPropertyName;
            Index = index;
        }
    }
}
