

using OfficeOpenXml;

namespace SchoolPilot.Export.Models
{
    public class HyperlinkReceiverCellData
    {
        public HyperlinkReceiverCellData(ExcelRange cellRange)
        {
            CellRange = cellRange;
        }

        public ExcelRange CellRange { get; set; }

        /// <summary>
        /// Any extra keys that this cell is looking for. If the nested list has multiple options, it means any of them can match a source key.
        /// These are in addition the the RangeKey that would prefix each of these.
        /// </summary>
        /// This is list of lists, because some receivers may allow multiple options for a single field.
        public List<List<string>> ColumnsKeys { get; set; } = new List<List<string>>();
    }

    public class HyperlinkSourceCellData
    {
        public HyperlinkSourceCellData()
        {
        }

        public HyperlinkSourceCellData(string worksheet, string address)
        {
            WorksheetName = worksheet;
            FullAddress = address;
        }

        public string WorksheetName { get; set; }

        public string FullAddress { get; set; }

        /// <summary>
        /// Any extra keys that can apply to this cell. These are in addition the the RangeKey that would prefix each of these.
        /// </summary>
        public List<string> CellKeys { get; set; }
    }

    public class HyperlinkCellDataWrapper
    {
        public HyperlinkCellDataWrapper()
        {
            SourceCells = new List<HyperlinkSourceCellData>();
            ReceiverCells = new List<HyperlinkReceiverCellData>();
        }

        public List<HyperlinkSourceCellData> SourceCells { get; set; }

        public List<HyperlinkReceiverCellData> ReceiverCells { get; set; }
    }
}
