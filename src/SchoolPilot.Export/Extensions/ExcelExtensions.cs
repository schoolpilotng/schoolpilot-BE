

//using FastMember;
//using OfficeOpenXml;
//using SchoolPilot.Common.Extensions;
//using SchoolPilot.Export.Attributes;
//using SchoolPilot.Export.Enums;
//using SchoolPilot.Export.Models;
//using System.Collections;
//using System.Drawing;

//namespace SchoolPilot.Export.Extensions
//{
//    public static class ExcelExtensions
//    {
//        public static ExcelRange GetRowDataHyperlinkCells(this ExcelWorksheet worksheet, int startRow, int startColumn, Dictionary<string, HyperlinkCellDataWrapper> hyperlinkCellsData, ExportHyperlinkHeaderAttribute exportHyperlinkHeaderAttribute,
//                                          TypeAccessor accessor, object rowData)
//        {
//            return GetHyperlinkCells(worksheet, startRow, startColumn, hyperlinkCellsData, exportHyperlinkHeaderAttribute, CellType.RowData, accessor, rowData);
//        }

//        public static ExcelRange GetAggregateHyperlinkCells(this ExcelWorksheet worksheet, int startRow, int startColumn, Dictionary<string, HyperlinkCellDataWrapper> hyperlinkCellsData, ExportHyperlinkHeaderAttribute exportHyperlinkHeaderAttribute,
//                                                   AggregateType aggregateType, List<object> sumIfGroupData = null)
//        {
//            return GetHyperlinkCells(worksheet, startRow, startColumn, hyperlinkCellsData, exportHyperlinkHeaderAttribute, CellType.Aggregate, null, sumIfGroupData, aggregateType);
//        }

//        public static ExcelRange GetHeaderHyperlinkCells(this ExcelWorksheet worksheet, int startRow, int startColumn, Dictionary<string, HyperlinkCellDataWrapper> hyperlinkCellsData, ExportHyperlinkHeaderAttribute exportHyperlinkHeaderAttribute)
//        {
//            return GetHyperlinkCells(worksheet, startRow, startColumn, hyperlinkCellsData, exportHyperlinkHeaderAttribute, CellType.Header);
//        }

//        private static ExcelRange GetHyperlinkCells(ExcelWorksheet worksheet, int startRow, int startColumn, Dictionary<string, HyperlinkCellDataWrapper> hyperlinkCellsData, ExportHyperlinkHeaderAttribute hyperlinkHeader,
//                                  CellType type, TypeAccessor accessor = null, object referenceData = null, AggregateType aggregateType = AggregateType.None)
//        {
//            var cellRange = worksheet.Cells[startRow, startColumn];
//            if (hyperlinkHeader == null || (hyperlinkHeader.CellType & type) == 0)
//            {
//                return cellRange;
//            }

//            var rangeKey = hyperlinkHeader.BaseKey;
//            var sourceCellKeys = new List<string>();
//            var receiverCellKeys = new List<List<string>>();

//            //If the data source is sheet dependent, add the sheet name to the base key
//            if (hyperlinkHeader.IsSheetDependent && hyperlinkHeader.IsDataSource)
//            {
//                rangeKey += worksheet.Name;
//            }

//            switch (type)
//            {
//                case CellType.RowData when hyperlinkHeader.CellType.ContainsFlag(CellType.RowData):
//                    //Column Reference should generally be set, but there are scenarios where row's are specified individually (GL Export) and thus
//                    // have unique keys not dependent on another column's value
//                    if (hyperlinkHeader.ColumnReference.IsNullOrEmpty())
//                    {
//                        break;
//                    }

//                    var firstReference = true;
//                    foreach (var column in hyperlinkHeader.ColumnReference)
//                    {
//                        var columnValue = accessor?[referenceData, column];
//                        if (hyperlinkHeader.IsDataSource)
//                        {
//                            sourceCellKeys.Add(columnValue?.ToString());
//                        }
//                        else
//                        {
//                            if (columnValue != null
//                                && columnValue is IList listValue
//                                && columnValue.GetType().GetInterfaces().Contains(typeof(ICollection)))
//                            {
//                                var columnKeys = new List<string>();
//                                foreach (var value in listValue)
//                                {
//                                    columnKeys.Add(value?.ToString());
//                                }

//                                receiverCellKeys.Add(columnKeys);
//                            }
//                            else
//                            {
//                                var stringValue = columnValue?.ToString();
//                                //If this is a sheet dependent receiver, that means it's first reference should be added to the base key
//                                if (hyperlinkHeader.IsSheetDependent && firstReference)
//                                {
//                                    rangeKey += stringValue;
//                                }
//                                else
//                                {
//                                    receiverCellKeys.Add(new List<string>
//                                    {
//                                        stringValue
//                                    });
//                                }
//                            }
//                        }

//                        firstReference = false;
//                    }

//                    break;

//                case CellType.Aggregate when hyperlinkHeader.CellType.ContainsFlag(CellType.Aggregate):

//                    //If this is an aggregate group field, first add the group key as that functionally is a row data reference column.
//                    if (aggregateType == AggregateType.SumIfByGroup && referenceData is List<object> sumIfGroupData)
//                    {
//                        var firstColumn = true;
//                        foreach (var column in sumIfGroupData)
//                        {
//                            var columnKey = column.ToString();
//                            //If this is a sheet dependent receiver, that means it's first reference should be added to the base key
//                            if (hyperlinkHeader.IsSheetDependent && firstColumn && !hyperlinkHeader.IsDataSource)
//                            {
//                                rangeKey += columnKey;
//                            }
//                            else
//                            {
//                                if (hyperlinkHeader.IsDataSource)
//                                {
//                                    sourceCellKeys.Add(columnKey);
//                                }
//                                else
//                                {
//                                    receiverCellKeys.Add(new List<string>
//                                    {
//                                        columnKey
//                                    });
//                                }
//                            }

//                            firstColumn = false;
//                        }
//                    }

//                    rangeKey += aggregateType.GetDescription();

//                    break;
//            }

//            if (hyperlinkHeader.DataSourceAggregateType.HasValue)
//            {
//                rangeKey += hyperlinkHeader.DataSourceAggregateType.Value.GetDescription();
//            }

//            if (!hyperlinkCellsData.TryGetValue(rangeKey, out var cellsWrapper))
//            {
//                cellsWrapper = new HyperlinkCellDataWrapper();
//                hyperlinkCellsData[rangeKey] = cellsWrapper;
//            }

//            if (hyperlinkHeader.IsDataSource)
//            {
//                cellsWrapper.SourceCells.Add(new HyperlinkSourceCellData(cellRange.Worksheet.Name, cellRange.FullAddress)
//                {
//                    CellKeys = sourceCellKeys
//                });
//            }
//            else
//            {
//                cellsWrapper.ReceiverCells.Add(new HyperlinkCellData(cellRange)
//                {
//                    ColumnsKeys = receiverCellKeys
//                });
//            }

//            return cellRange;
//        }

//        public static void SetHyperlinks(this Dictionary<string, HyperlinkCellDataWrapper> hyperlinkCellsData)
//        {
//            foreach (var hyperlinkCells in hyperlinkCellsData)
//            {
//                var sourceCells = hyperlinkCells.Value.SourceCells;
//                var receiverCells = hyperlinkCells.Value.ReceiverCells;
//                if (!sourceCells.Any() || !receiverCells.Any())
//                {
//                    continue;
//                }

//                foreach (var receiverData in receiverCells)
//                {
//                    var receiverValue = receiverData.CellRange.Value;

//                    //Find all the source cells where each receiver column key list has at least one match
//                    var matchingSources = sourceCells.Where(w => receiverData.ColumnsKeys.All(a => a.Any(aa => w.CellKeys.Contains(aa)))).ToList();

//                    //The source ranges must all be on the same sheet for a hyperlink to work. If they are not, it means extra specificity needs to be given in the hyperlink headers' setup.
//                    if (!matchingSources.Any() || matchingSources.Any(a => matchingSources.Any(aa => a.WorksheetName != aa.WorksheetName)))
//                    {
//                        continue;
//                    }

//                    var receiverCell = receiverData.CellRange;

//                    //Address format: "#'{sheetName}'!{cell},'{sheetName}'!{cell},..."
//                    var linkAddress = "#" + string.Join(",", matchingSources.Select(s => s.FullAddress));

//                    //We are using the URI overload and restating the value, which has to happen since setting the hyperlink seems to remove the value,
//                    // as using the address and display name requires getting the string formatting for the field
//                    // which would then require passing through that header formatting
//                    receiverCell.Hyperlink = new ExcelHyperLink(linkAddress, UriKind.Relative);
//                    receiverCell.Value = receiverValue;
//                    receiverCell.Style.Font.Color.SetColor(Color.Blue);
//                    receiverCell.Style.Font.UnderLine = true;
//                }

//            }
//        }

//        public static string GetSumIfByGroupKey(this List<SumIfByGroupData> groupData)
//        {
//            return string.Join(" - ", groupData.Select(s => s.DisplayValue()).Where(w => w != string.Empty));
//        }

//    }
//}
