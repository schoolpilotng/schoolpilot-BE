

using OfficeOpenXml;
using OfficeOpenXml.Style;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Export.Enums;
using SchoolPilot.Export.Interfaces;

namespace SchoolPilot.Export.Builders
{
    public partial class ExcelBuilder
    {
        public class GroupAggregate
        {
            private readonly IColumnHeaderInfo _header;

            private readonly int _rowStart;
            private readonly int _column;

            public string GroupName { get; set; }


            public GroupAggregate(IColumnHeaderInfo header, int rowStart, int column)
            {
                _header = header;
                _rowStart = rowStart;
                _column = column;
            }

            public void Format(ExcelWorksheet worksheet, int aggregateRow)
            {
                var startAddress = worksheet.Cells[_rowStart, _column].Address;
                var endAddress = worksheet.Cells[aggregateRow - 1, _column].Address;

                var aggregateCell = worksheet.Cells[aggregateRow, _column];

                //NOTE: Not all aggregate types are supported. If others are needed, they will need to be implemented
                if (_header.Aggregate.ContainsFlag(AggregateType.Sum))
                {
                    //We use SUBTOTAL(9 instead of SUM, as SUBTOTAL will ignore other SUBTOTAL included in their range.
                    //SUBTOTAL with 9 means it will use sum internally.
                    aggregateCell.Formula = $"SUBTOTAL(9,{startAddress}:{endAddress})";
                    aggregateCell.Style.Numberformat.Format = _header.GetAggregateDataFormat(AggregateType.Sum);
                }
                else if (_header.Aggregate.ContainsFlag(AggregateType.SumIf))
                {
                    var criteria = new List<string>();
                    for (var i = 0; i < _header.AggregateFilterParameters.Length; i += 2)
                    {
                        var filterCheckStartAddress = worksheet.Cells[_rowStart, int.Parse(_header.AggregateFilterParameters[0])].Address;
                        var filterCheckEndAddress = worksheet.Cells[aggregateRow - 1, int.Parse(_header.AggregateFilterParameters[0])].Address;

                        criteria.Add($@"{filterCheckStartAddress}:{filterCheckEndAddress},""{_header.AggregateFilterParameters[1]}""");
                    }

                    aggregateCell.Formula = $"SUMIFS({startAddress}:{endAddress}, {string.Join(",", criteria)})";
                    aggregateCell.Style.Numberformat.Format = _header.GetAggregateDataFormat(AggregateType.SumIf);
                }
                else if (_header.Aggregate.ContainsFlag(AggregateType.Count))
                {
                    aggregateCell.Formula = $"SUBTOTAL(3,{startAddress}:{endAddress})";
                }

                if (GroupName != null)
                {
                    var averageCellHeader = worksheet.Cells[aggregateRow, _column - 1];
                    averageCellHeader.Value = GroupName + " Total:";
                    averageCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                }
            }
        }
    }
}
