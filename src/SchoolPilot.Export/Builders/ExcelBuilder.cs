

using OfficeOpenXml;
using OfficeOpenXml.Style;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Export.Enums;
using SchoolPilot.Export.Interfaces;
using SchoolPilot.Export.Models;
using System.Collections;
using System.Drawing;

namespace SchoolPilot.Export.Builders
{
    public interface IExcelBuilder
    {
        (ExcelWorksheet worksheet, ExcelBuilder.RowCounter rowCounter) AddWorkSheet<T>(IReportHeaderInfo headerInfo, IColumnHeaderInfo[] columnHeaders, IEnumerable<T> objects) where T : class;

        (ExcelWorksheet worksheet, ExcelBuilder.RowCounter rowCounter) AddWorkSheet<T, TKey>(IReportHeaderInfo headerInfo, IColumnHeaderInfo[] columnHeaders, IEnumerable<IGrouping<TKey, T>> objects, Func<T, string> getGroupNameFunc, bool HasNestedItem)
            where T : class;

        MemoryStream Generate();
    }

    public partial class ExcelBuilder : IExcelBuilder, IDisposable
    {
        private readonly MemoryStream _stream;
        private readonly ExcelPackage _package;
        private readonly Color _zebraColor;
        private bool _hasGroupAggregates;
        private static HashSet<int> _columnsUsedForNesting;
        private Dictionary<int, HashSet<object>> _sumIfByGroupMapping;

        public ExcelBuilder()
        {
            _stream = new MemoryStream();
            _package = new ExcelPackage(_stream);
            _zebraColor = Color.FromArgb(221, 235, 247);
            _hasGroupAggregates = false;
            _sumIfByGroupMapping = new Dictionary<int, HashSet<object>>();
        }

        public void Dispose()
        {
            _package.Dispose();
        }

        public MemoryStream Generate()
        {
            _package.Save();
            return _stream;
        }

        public (ExcelWorksheet worksheet, RowCounter rowCounter) AddWorkSheet<T>(IReportHeaderInfo headerInfo, IColumnHeaderInfo[] columnHeaders, IEnumerable<T> data)
            where T : class
        {
            var worksheet = _package.Workbook.Worksheets.Add(headerInfo.WorkSheetName);

            var rowCounter = new RowCounter(1);
            var excelSheetWidth = CalculateExcelSheetWidth(headerInfo, columnHeaders, out var hasNestedRows);

            rowCounter = SetTitleAndCoverage(worksheet, rowCounter, headerInfo, excelSheetWidth);
            rowCounter = SetColumnHeadings(worksheet, columnHeaders, headerInfo.Filter, rowCounter);

            var startRowOfData = rowCounter;
            rowCounter = SetDataRowsAsync(worksheet, columnHeaders.Where(w => w.IncludeColumn(headerInfo.Filter, false)).ToArray(),
                data, rowCounter, excelSheetWidth, headerInfo);
            rowCounter = SetTotals(worksheet, columnHeaders, headerInfo.Filter, startRowOfData, rowCounter, hasNestedRows);

            worksheet.Calculate();

            return (worksheet, rowCounter);
        }

        public (ExcelWorksheet worksheet, RowCounter rowCounter) AddWorkSheet<T, TKey>(IReportHeaderInfo headerInfo,
            IColumnHeaderInfo[] columnHeaders, IEnumerable<IGrouping<TKey, T>> data, Func<T, string> getGroupNameFunc, bool hasNestedItem)
            where T : class
        {
            var worksheet = _package.Workbook.Worksheets.Add(headerInfo.WorkSheetName);

            var rowCounter = new RowCounter(1);

            var excelSheetWidth = CalculateExcelSheetWidth(headerInfo, columnHeaders, out var _);

            rowCounter = SetTitleAndCoverage(worksheet, rowCounter, headerInfo, excelSheetWidth);
            rowCounter = SetColumnHeadings(worksheet, columnHeaders, headerInfo.Filter, rowCounter);

            var startRowOfData = rowCounter;
            rowCounter = SetDataRowsAsync(worksheet, columnHeaders.Where(w => w.IncludeColumn(headerInfo.Filter, !hasNestedItem)).ToArray(), data, getGroupNameFunc, rowCounter, excelSheetWidth);
            rowCounter = SetTotals(worksheet, columnHeaders, headerInfo.Filter, startRowOfData, rowCounter, hasNestedItem);

            worksheet.Calculate();

            return (worksheet, rowCounter);
        }

        public (ExcelWorksheet worksheet, RowCounter rowCounter) AddToWorkSheet<T>(ExcelWorksheet worksheet, RowCounter rowCounter,
            IReportHeaderInfo headerInfo, IColumnHeaderInfo[] columnHeaders,
            IEnumerable<T> data)
            where T : class
        {
            rowCounter.NextRow();

            var excelSheetWidth = CalculateExcelSheetWidth(headerInfo, columnHeaders, out var hasNestedRows);

            rowCounter = SetSubTableTitle(worksheet, rowCounter, headerInfo, excelSheetWidth);
            rowCounter = SetColumnHeadings(worksheet, columnHeaders, headerInfo.Filter, rowCounter);

            var startRowOfData = rowCounter;
            var dataColumns = columnHeaders.Where(w => w.IncludeColumn(headerInfo.Filter, false)).ToArray();
            rowCounter = SetDataRowsAsync(worksheet, dataColumns, data, rowCounter, excelSheetWidth, headerInfo);
            rowCounter = SetTotals(worksheet, columnHeaders, headerInfo.Filter, startRowOfData, rowCounter, hasNestedRows);

            worksheet.Calculate();
            worksheet.View.UnFreezePanes();

            return (worksheet, rowCounter);
        }

        public static RowCounter SetTitleAndCoverage(ExcelWorksheet worksheet, RowCounter rowCounter,
            IReportHeaderInfo headerInfo, int columnHeadersLength)
        {
            var headers = headerInfo.Title + Environment.NewLine + headerInfo.SubTitle + Environment.NewLine + string.Join(Environment.NewLine, headerInfo.Headers);

            var headerCell = worksheet.Cells[rowCounter, 1];
            worksheet.Cells[rowCounter, 1, rowCounter, columnHeadersLength].Merge = true;
            worksheet.Row(rowCounter).Height = headers.Split('\n').Length * 16;
            headerCell.Style.Font.Size = 12;
            headerCell.Style.Font.Bold = true;
            headerCell.Style.WrapText = true;
            headerCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            headerCell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(57, 242, 242, 242));
            headerCell.Value = headers;
            rowCounter.NextRow();

            return !headerInfo.TableHeader.IsNullOrEmpty()
                ? SetSubTableTitle(worksheet, rowCounter, headerInfo, columnHeadersLength)
                : rowCounter;
        }

        public static RowCounter SetSubTableTitle(ExcelWorksheet worksheet, RowCounter rowCounter,
            IReportHeaderInfo headerInfo, int columnHeadersLength)
        {
            var headerCell = worksheet.Cells[rowCounter, 1];
            worksheet.Cells[rowCounter, 1, rowCounter, columnHeadersLength].Merge = true;
            headerCell.Style.Font.Size = 12;
            headerCell.Style.Font.Bold = true;
            headerCell.Style.WrapText = true;
            headerCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            headerCell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            headerCell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(180, 198, 231));
            headerCell.Value = headerInfo.TableHeader;
            return rowCounter;
        }

        private static RowCounter SetColumnHeadings(ExcelWorksheet worksheet, IColumnHeaderInfo[] columnHeaders, IFilter reportFilter, RowCounter rowCounter)
        {
            rowCounter.NextRow();

            var indexSkip = 0;
            foreach (var header in columnHeaders)
            {
                //We use index skip to denote the number of column we are skipping,
                //so that we can shift the index of all the columns after the skipped column.
                var index = header.Index - indexSkip;
                if (!header.IncludeColumn(reportFilter, true))
                {
                    indexSkip++;
                    continue;
                }

                var headerCell = worksheet.Cells[rowCounter, index];
                switch (header.HeaderHorizontalAlignment)
                {
                    case HorizontalAlignment.Center:
                        headerCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        break;
                    case HorizontalAlignment.Right:
                        headerCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        break;
                    default:
                        headerCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        break;
                }

                headerCell.Value = header.GetTitle(reportFilter);
                headerCell.Style.Font.Bold = true;
                headerCell.Style.WrapText = true;
                worksheet.Column(index).Width = header.Width;

                if (!string.IsNullOrEmpty(header.SubTitle))
                {
                    var headerSubTitleCell = worksheet.Cells[rowCounter - 1, index];
                    headerSubTitleCell.Value = header.SubTitle;
                    headerSubTitleCell.Style.WrapText = true;
                    headerSubTitleCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    headerSubTitleCell.Style.VerticalAlignment = ExcelVerticalAlignment.Top;
                }
            }
            rowCounter.NextRow();
            worksheet.View.FreezePanes(rowCounter, 1);
            return rowCounter;
        }

        /// <summary>
        /// Set the rows of data in the excel sheet for a list of data.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="worksheet"></param>
        /// <param name="columnHeaders"></param>
        /// <param name="objects"></param>
        /// <param name="rowCounter"></param>
        /// <param name="excelSheetWidth">The width of the data rows. This is needed instead of using the length of <paramref name="columnHeaders" /> as nested column headers need to be excluded from this number.</param>
        /// <param name="reportHeader"></param>
        /// <returns></returns>
        private RowCounter SetDataRowsAsync<T>(ExcelWorksheet worksheet, IColumnHeaderInfo[] columnHeaders,
            IEnumerable<T> objects, RowCounter rowCounter, int excelSheetWidth, IReportHeaderInfo reportHeader)
            where T : class
        {
            if (objects == null)
            {
                return rowCounter;
            }
            var hasData = false;
            var dataStartRow = rowCounter;
            var numberOfNestedGroups = 0;

            foreach (var obj in objects)
            {
                hasData = true;
                for (var column = 0; column < columnHeaders.Length; column++)
                {
                    var columnHeaderInfo = columnHeaders[column];
                    //Handling of a nested list of items in the row
                    //Check for the type, so that we are not slowing things down with the cast
                    if (columnHeaderInfo.Type == ColumnHeaderType.Nested && columnHeaderInfo is NestedColumnHeaderInfo nestedColumn)
                    {
                        var nestedParentRow = worksheet.Cells[rowCounter, 1, rowCounter, excelSheetWidth];
                        nestedParentRow.Style.Font.Bold = true;

                        foreach (var nestedObj in (IEnumerable)columnHeaderInfo.GetColumnValue(obj))
                        {
                            rowCounter.NextRow();

                            //Copies the parent's columns into the nested rows
                            if (reportHeader.IsRepeatingParentColumnsOnNestedRows)
                            {
                                var subRow = worksheet.Cells[rowCounter, 1, rowCounter, excelSheetWidth];
                                nestedParentRow.Copy(subRow);
                                subRow.Style.Font.Bold = false;
                            }

                            var indexOffSet = 0;
                            foreach (var columnInNested in nestedColumn.NestedColumns)
                            {
                                if (!columnInNested.IncludeColumn(reportHeader.Filter, false))
                                {
                                    indexOffSet--;
                                    continue;
                                }

                                var nestedWorksheetCell = worksheet.Cells[rowCounter, columnInNested.Index + indexOffSet];
                                nestedWorksheetCell.Value = columnInNested.GetColumnValue(nestedObj);
                                if (columnHeaderInfo.Type == ColumnHeaderType.Conditional)
                                {
                                    nestedWorksheetCell.Style.Numberformat.Format = ((ConditionalFormattedColumnHeaderInfo)columnInNested).GetDataFormat(nestedObj);
                                }
                            }
                        }

                        //Only apply the zebra stripe for every even group
                        if (numberOfNestedGroups % 2 == 0)
                        {
                            var groupAddress = new ExcelAddress(nestedParentRow.Start.Row, 1, rowCounter, excelSheetWidth);
                            var condition = worksheet.ConditionalFormatting.AddExpression(groupAddress);
                            condition.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            condition.Style.Fill.BackgroundColor.Color = _zebraColor;
                            condition.Formula = "TRUE";
                        }

                        numberOfNestedGroups++;
                        continue;
                    }

                    var worksheetCell = worksheet.Cells[rowCounter, column + 1];
                    worksheetCell.Value = columnHeaderInfo.GetColumnValue(obj);

                    if (columnHeaderInfo.Aggregate.HasFlag(AggregateType.SumIfByGroup))
                    {
                        //We subtract 1 because the Excel columns and rows are not zero-indexed, they start counting from 1.
                        //So if a column is specified as 1 in the aggregate params, the corresponding column in the columns array to check is 0 (1 - 1)
                        var columnToCheck = int.Parse(columnHeaderInfo.AggregateGroupParameters[0]) - 1;
                        var columnToCheckHeaderInfo = columnHeaders[columnToCheck];
                        _sumIfByGroupMapping.AddToList(columnHeaderInfo.Index, columnToCheckHeaderInfo.GetColumnValue(obj));
                    }

                    if (columnHeaderInfo.Type == ColumnHeaderType.Conditional)
                    {
                        worksheetCell.Style.Numberformat.Format = ((ConditionalFormattedColumnHeaderInfo)columnHeaderInfo).GetDataFormat(obj);
                    }
                }

                rowCounter.NextRow();

            }
            //If there are no data rows in the report.
            if (!hasData)
            {
                return rowCounter;
            }

            //When a excel sheet has nested rows, we need to apply the zebra striping on each group, thus we don't need this to run
            if (numberOfNestedGroups == 0)
            {
                //Zebra stripes the excel documents
                var bodyAddress = new ExcelAddress(dataStartRow, 1, rowCounter - 1, excelSheetWidth);
                var condition = worksheet.ConditionalFormatting.AddExpression(bodyAddress);
                condition.Style.Fill.PatternType = ExcelFillStyle.Solid;
                condition.Style.Fill.BackgroundColor.Color = _zebraColor;
                condition.Formula = "MOD(ROW(),2)";
            }

            return rowCounter;
        }

        private RowCounter SetDataRowsAsync<T, TKey>(ExcelWorksheet worksheet, IColumnHeaderInfo[] columnHeaders,
            IEnumerable<IGrouping<TKey, T>> objects, Func<T, string> getGroupNameFunc, RowCounter rowCounter, int excelSheetWidth)
            where T : class
        {
            if (objects == null)
            {
                return rowCounter;
            }
            var hasData = false;
            var dataStartRow = rowCounter;
            var numberOfNestedGroups = 0;


            foreach (var group in objects)
            {
                hasData = true;

                var groupAggregates = new Dictionary<int, GroupAggregate>();

                foreach (var obj in group)
                {
                    for (var column = 0; column < columnHeaders.Length; column++)
                    {
                        var columnHeaderInfo = columnHeaders[column];

                        //Nested column types are not handled for grouped excel sheets, as they cause issues with aggregates.
                        if (columnHeaderInfo.Type == ColumnHeaderType.Nested && columnHeaderInfo is NestedColumnHeaderInfo nestedColumn)
                        {
                            var nestedParentRow = worksheet.Cells[rowCounter, 1, rowCounter, excelSheetWidth];
                            nestedParentRow.Style.Font.Bold = true;

                            foreach (var nestedObj in (IEnumerable)columnHeaderInfo.GetColumnValue(obj))
                            {
                                rowCounter.NextRow();

                                foreach (var columnInNested in nestedColumn.NestedColumns)
                                {
                                    var nestedWorksheetCell = worksheet.Cells[rowCounter, columnInNested.Index];
                                    nestedWorksheetCell.Value = columnInNested.GetColumnValue(nestedObj);
                                    if (columnHeaderInfo.Type == ColumnHeaderType.Conditional)
                                    {
                                        nestedWorksheetCell.Style.Numberformat.Format = ((ConditionalFormattedColumnHeaderInfo)columnInNested).GetDataFormat(nestedObj);
                                    }
                                }
                            }

                            //Only apply the zebra stripe for every even group
                            if (numberOfNestedGroups % 2 == 0)
                            {
                                var groupAddress = new ExcelAddress(nestedParentRow.Start.Row, 1, rowCounter, excelSheetWidth);
                                var condition = worksheet.ConditionalFormatting.AddExpression(groupAddress);
                                condition.Style.Fill.PatternType = ExcelFillStyle.Solid;
                                condition.Style.Fill.BackgroundColor.Color = _zebraColor;
                                condition.Formula = "TRUE";
                            }

                            numberOfNestedGroups++;
                            continue;
                        }

                        if (columnHeaderInfo.Aggregate != AggregateType.None)
                        {
                            if (!groupAggregates.TryGetValue(column, out var groupAggregate))
                            {
                                groupAggregate = groupAggregates[column] = new GroupAggregate(columnHeaderInfo, rowCounter, column + 1);
                            }

                            if (groupAggregates.Count == 1)
                            {
                                groupAggregate.GroupName = getGroupNameFunc(obj);
                            }
                        }
                        var worksheetCell = worksheet.Cells[rowCounter, column + 1];
                        worksheetCell.Value = columnHeaderInfo.GetColumnValue(obj);

                        if (columnHeaderInfo.Aggregate.HasFlag(AggregateType.SumIfByGroup))
                        {
                            //We subtract 1 because the Excel columns and rows are not zero-indexed, they start counting from 1.
                            //So if a column is specified as 1 in the aggregate params, the corresponding column in the columns array to check is 0 (1 - 1)
                            var columnToCheck = int.Parse(columnHeaderInfo.AggregateGroupParameters[0]) - 1;
                            var columnToCheckHeaderInfo = columnHeaders[columnToCheck];
                            _sumIfByGroupMapping.AddToList(columnHeaderInfo.Index, columnToCheckHeaderInfo.GetColumnValue(obj));
                        }
                        if (columnHeaderInfo.Type == ColumnHeaderType.Conditional)
                        {
                            worksheetCell.Style.Numberformat.Format = ((ConditionalFormattedColumnHeaderInfo)columnHeaderInfo).GetDataFormat(obj);
                        }
                    }
                    rowCounter.NextRow();
                }

                if (groupAggregates.Count > 0)
                {
                    _hasGroupAggregates = true;
                    foreach (var groupAggregate in groupAggregates.Values)
                    {
                        groupAggregate.Format(worksheet, rowCounter);
                    }

                    var columnsCount = columnHeaders.Length;
                    if (numberOfNestedGroups != 0)
                    {
                        columnsCount--;
                    }

                    var groupAggregateRow = worksheet.Cells[rowCounter, 1, rowCounter, columnsCount];
                    groupAggregateRow.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    groupAggregateRow.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(222, 222, 222));
                    groupAggregateRow.Style.Font.Size = 12;
                    groupAggregateRow.Style.Font.Bold = true;
                }

                rowCounter.NextRow();
            }
            //If there are no data rows in the report.
            if (!hasData)
            {
                return rowCounter;
            }
            //Zebra stripes the excel documents

            if (numberOfNestedGroups == 0)
            {
                var bodyAddress = new ExcelAddress(dataStartRow, 1, rowCounter - 1, columnHeaders.Length);
                var conditions = worksheet.ConditionalFormatting.AddExpression(bodyAddress);
                conditions.Style.Fill.PatternType = ExcelFillStyle.Solid;
                conditions.Style.Fill.BackgroundColor.Color = _zebraColor;
                conditions.Formula = "=MOD(ROW(),2)";
            }

            return rowCounter;
        }

        private RowCounter SetTotals(ExcelWorksheet worksheet, IColumnHeaderInfo[] columnHeaders, IFilter filter, int startRowOfData, RowCounter rowCounter, bool hasNestedRows)
        {
            var foundAggregate = AggregateType.None;
            var totalRowIndex = rowCounter + 1;
            var averageRowIndex = rowCounter + 1;
            var indexSkip = 0;
            var rowIndexByAggregateGroup = new Dictionary<object, int>();
            // Format and Total
            foreach (var header in columnHeaders)
            {
                var headerIndex = header.Index - indexSkip;
                //We use index skip to denote the number of column we are skipping,
                //so that we can shift the index of all the columns after the skipped column.
                if (!header.IncludeColumn(filter, true))
                {
                    indexSkip++;
                    continue;
                }

                var worksheetColumnCells =
                    worksheet.Cells[startRowOfData, headerIndex, rowCounter, headerIndex];

                switch (header.DataHorizontalAlignment)
                {
                    case HorizontalAlignment.Center:
                        worksheetColumnCells.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        break;
                    case HorizontalAlignment.Left:
                        worksheetColumnCells.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        break;
                    case HorizontalAlignment.Right:
                        worksheetColumnCells.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        break;
                }

                if (header.DataFormat != string.Empty)
                {
                    //Conditional headers set the format on each cell.
                    if (header.Type != ColumnHeaderType.Conditional)
                    {
                        //Sets the format for number, dates, etc..
                        worksheetColumnCells.Style.Numberformat.Format = null;
                        worksheetColumnCells.Style.Numberformat.Format = header.DataFormat;
                    }
                }

                if (header.Aggregate != AggregateType.None)
                {
                    var startAddress = worksheet.Cells[startRowOfData, headerIndex].Address;
                    var endAddress = worksheet.Cells[rowCounter - 1, headerIndex].Address;

                    //If the aggregate has sum or count, and this is the first header to have either of them
                    //then we need to add the total label to the row
                    if (header.Aggregate.HasTotalAggregate() && !hasNestedRows)
                    {
                        if (!foundAggregate.HasTotalAggregate())
                        {
                            //We add the total aggregate (count, sum) to the found aggregate variable, so we don't add the label for total again
                            //We don't just add header.Aggregate to it as header.Aggregate could have the average aggregate
                            foundAggregate |= AggregateType.Count | AggregateType.Sum;

                            //If the found aggregate had an average come up first, then the totals row will be after the average row.
                            if (foundAggregate.HasAverageAggregate())
                            {
                                totalRowIndex++;
                            }

                            //Here, we check if the header has the SumIfByGroup aggregate type, extract the mapping from the dictionary  and then
                            //set the appropriate aggregate label. We also keep track of the row index that each belongs to so that we know
                            //where to set the formula.
                            if (header.Aggregate.ContainsFlag(AggregateType.SumIfByGroup))
                            {
                                //header.Index is used instead of headerIndex because header.Index represents the actual index used in adding the _sumIfByGroupMapping
                                var hasSumIfByGroup = _sumIfByGroupMapping.TryGetValue(header.Index, out var aggregateGroups);

                                if (hasSumIfByGroup)
                                {
                                    foreach (var group in aggregateGroups)
                                    {
                                        var customAggregateCellHeader = worksheet.Cells[totalRowIndex, headerIndex - 1];

                                        customAggregateCellHeader.Value = group;

                                        customAggregateCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

                                        rowIndexByAggregateGroup[group] = totalRowIndex;

                                        totalRowIndex++;
                                    }
                                }
                            }

                            var totalCellHeader = worksheet.Cells[totalRowIndex, headerIndex - 1];

                            totalCellHeader.Value = _hasGroupAggregates || _sumIfByGroupMapping.Any()
                                ? "Grand Total:"
                                : "Total:";
                            totalCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        }

                        //Check if there is a SumIfByGroup aggregate type and set its values.
                        if (header.Aggregate.ContainsFlag(AggregateType.SumIfByGroup))
                        {
                            //header.Index is used instead of headerIndex because header.Index represents the actual index used in adding the _sumIfByGroupMapping
                            var hasSumIfByGroup = _sumIfByGroupMapping.TryGetValue(header.Index, out var aggregateGroups);

                            if (hasSumIfByGroup)
                            {
                                //this will get the range of cells that we are using to test our SUMIF condition
                                var columnCheckStartAddress = worksheet.Cells[startRowOfData, int.Parse(header.AggregateFilterParameters[0])].Address;
                                var columnCheckEndAddress = worksheet.Cells[rowCounter - 1, int.Parse(header.AggregateFilterParameters[0])].Address;

                                foreach (var group in aggregateGroups)
                                {
                                    var rowIndex = rowIndexByAggregateGroup[group];

                                    var customAggregateCell = worksheet.Cells[rowIndex, headerIndex];

                                    //"" is used so that if the criteria has () in it, it doesn't interfere with the formula.
                                    var criteria = $@"""{group}""";
                                    customAggregateCell.Formula = $"SUMIF({columnCheckStartAddress}:{columnCheckEndAddress},{criteria},{startAddress}:{endAddress})";
                                    customAggregateCell.Style.Numberformat.Format = header.GetAggregateDataFormat(AggregateType.SumIfByGroup);


                                }
                            }
                        }

                        var aggregateCell = worksheet.Cells[totalRowIndex, headerIndex];
                        if (header.Aggregate.ContainsFlag(AggregateType.Sum))
                        {
                            //We use SUBTOTAL instead of SUM, as SUBTOTAL will ignore other SUBTOTAL included in their range.
                            //SUBTOTAL with 9 means it will use sum internally.
                            aggregateCell.Formula = $"SUBTOTAL(9,{startAddress}:{endAddress})";
                            aggregateCell.Style.Numberformat.Format = header.DataFormat;
                        }
                        else
                        {
                            //We use SUBTOTAL instead of ROWS, as SUBTOTAL will ignore other SUBTOTAL included in their range.
                            //SUBTOTAL with 3 means it will use COUNTA internally, which will count the number of non empty rows (empty string is counted).
                            aggregateCell.Formula = $"SUBTOTAL(3,{startAddress}:{endAddress})";
                        }
                    }

                    //If the aggregate has sumif, and this is the first header to have either of them
                    //then we need to add the total label to the row
                    if (header.Aggregate.HasTotalAggregateNested() && hasNestedRows)
                    {
                        if (!foundAggregate.HasTotalAggregate())
                        {
                            //We add the total aggregate (count, sum) to the found aggregate variable, so we don't add the label for total again
                            //We don't just add header.Aggregate to it as header.Aggregate could have the average aggregate
                            foundAggregate |= AggregateType.Count | AggregateType.SumIf;

                            //If the found aggregate had an average come up first, then the totals row will be after the average row.
                            if (foundAggregate.HasAverageAggregate())
                            {
                                totalRowIndex++;
                            }

                            //Here, we check if the header has the SumIfByGroup aggregate type, extract the mapping from the dictionary  and then
                            //set the appropriate aggregate label. We also keep track of the row index that each belongs to so that we know
                            //where to set the formula.
                            if (header.Aggregate.ContainsFlag(AggregateType.SumIfByGroup))
                            {
                                //header.Index is used instead of headerIndex because header.Index represents the actual index used in adding the _sumIfByGroupMapping
                                var hasSumIfByGroup = _sumIfByGroupMapping.TryGetValue(header.Index, out var aggregateGroups);

                                if (hasSumIfByGroup)
                                {
                                    foreach (var group in aggregateGroups)
                                    {
                                        var customAggregateCellHeader = worksheet.Cells[totalRowIndex, headerIndex - 1];

                                        customAggregateCellHeader.Value = group;

                                        customAggregateCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

                                        rowIndexByAggregateGroup[group] = totalRowIndex;

                                        totalRowIndex++;
                                    }
                                }
                            }

                            var totalCellHeader = worksheet.Cells[totalRowIndex, headerIndex - 1];

                            totalCellHeader.Value = _hasGroupAggregates || _sumIfByGroupMapping.Any()
                                ? "Grand Total:"
                                : "Total:";
                            totalCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        }

                        var criteria = new List<string>();
                        for (var i = 0; i < header.AggregateFilterParameters.Length; i += 2)
                        {
                            var filterCheckStartAddress = worksheet.Cells[startRowOfData, int.Parse(header.AggregateFilterParameters[0])].Address;
                            var filterCheckEndAddress = worksheet.Cells[rowCounter - 1, int.Parse(header.AggregateFilterParameters[0])].Address;

                            criteria.Add($@"{filterCheckStartAddress}:{filterCheckEndAddress},""{header.AggregateFilterParameters[1]}""");
                        }

                        //Check if there is a SumIfByGroup aggregate type and set its values.
                        if (header.Aggregate.ContainsFlag(AggregateType.SumIfByGroup))
                        {
                            //header.Index is used instead of headerIndex because header.Index represents the actual index used in adding the _sumIfByGroupMapping
                            var hasSumIfByGroup = _sumIfByGroupMapping.TryGetValue(header.Index, out var aggregateGroups);

                            if (hasSumIfByGroup)
                            {
                                foreach (var group in aggregateGroups)
                                {
                                    var rowIndex = rowIndexByAggregateGroup[group];

                                    var customAggregateCell = worksheet.Cells[rowIndex, headerIndex];

                                    var groupCriteria = new List<string>(criteria);

                                    //this will get the range of cells that we are using to test this condition
                                    var groupCheckStartAddress = worksheet.Cells[startRowOfData, int.Parse(header.AggregateGroupParameters[0])].Address;
                                    var groupCheckEndAddress = worksheet.Cells[rowCounter - 1, int.Parse(header.AggregateGroupParameters[0])].Address;

                                    //"" is used so that if the criteria has () in it, it doesn't interfere with the formula.
                                    groupCriteria.Add($@"{groupCheckStartAddress}:{groupCheckEndAddress},""{group}""");

                                    customAggregateCell.Formula = $"SUMIFS({startAddress}:{endAddress},{string.Join(",", groupCriteria)})";
                                    customAggregateCell.Style.Numberformat.Format = header.GetAggregateDataFormat(AggregateType.SumIfByGroup);
                                }
                            }
                        }

                        var aggregateCell = worksheet.Cells[totalRowIndex, headerIndex];
                        var criteriaJoined = string.Join(",", criteria);
                        if (header.Aggregate.ContainsFlag(AggregateType.SumIf))
                        {
                            //We use SUMIF, because we want to sum up cells based on a condition 
                            aggregateCell.Formula = $"SUMIFS({startAddress}:{endAddress}, {criteriaJoined})";
                            aggregateCell.Style.Numberformat.Format = header.DataFormat;
                        }
                        else
                        {
                            aggregateCell.Formula = $"COUNTIFS({criteriaJoined})";
                        }
                    }

                    if (header.Aggregate.HasAverageAggregate() && !hasNestedRows)
                    {
                        if (!foundAggregate.HasAverageAggregate())
                        {
                            foundAggregate |= AggregateType.Average;

                            //If the found aggregate had a total row come up first, then the average row will be after the total row.
                            if (foundAggregate.HasTotalAggregate())
                            {
                                averageRowIndex++;
                            }

                            var averageCellHeader = worksheet.Cells[averageRowIndex, headerIndex - 1];
                            averageCellHeader.Value = "Average:";
                            averageCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        }
                        //We use SUBTOTAL instead of AVERAGE, as SUBTOTAL will ignore other SUBTOTAL included in their range.
                        //SUBTOTAL with 1 means it will use AVERAGE internally
                        var aggregateCell = worksheet.Cells[averageRowIndex, headerIndex];
                        aggregateCell.Formula = $"SUBTOTAL(1,{startAddress}:{endAddress})";
                        aggregateCell.Style.Numberformat.Format = header.DataFormat;
                    }

                    else if (header.Aggregate.HasMedianAggregate() && !hasNestedRows)
                    {
                        if (!foundAggregate.HasMedianAggregate())
                        {
                            foundAggregate |= AggregateType.Median;

                            //If the found aggregate had a total row come up first, then the median row will be after the total row.
                            if (foundAggregate.HasTotalAggregate())
                            {
                                averageRowIndex++;
                            }

                            var averageCellHeader = worksheet.Cells[averageRowIndex, headerIndex - 1];
                            averageCellHeader.Value = "Median:";
                            averageCellHeader.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                        }
                        //We use AGGREGATE instead of MEDIAN, as AGGREGATE with 3 will ignore nested SUBTOTAL, AGGREGATE functions, hidden rows, and error values
                        //AGGREGATE with 12 means it will use MEDIAN internally
                        var aggregateCell = worksheet.Cells[averageRowIndex, headerIndex];
                        aggregateCell.Formula = $"MEDIAN({startAddress}:{endAddress})";
                        aggregateCell.Style.Numberformat.Format = header.DataFormat;
                    }
                }
            }
            //If the foundAggregate is not none, then aggregate rows exist.
            if (foundAggregate != AggregateType.None)
            {
                //Format every row that was added
                for (var i = rowCounter + 1; i <= totalRowIndex; i++)
                {
                    var currentAggregateRow = worksheet.Cells[i, 1, i, columnHeaders.Length];
                    currentAggregateRow.Style.Fill.PatternType = ExcelFillStyle.Solid;

                    if (i == totalRowIndex)
                    {
                        currentAggregateRow.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(192, 192, 192));
                    }
                    else
                    {
                        currentAggregateRow.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(222, 222, 222));
                    }

                    currentAggregateRow.Style.Font.Size = 12;
                    currentAggregateRow.Style.Font.Bold = true;
                    rowCounter.NextRow();
                }

                rowCounter.NextRow();
            }

            return rowCounter;
        }

        private static int CalculateExcelSheetWidth(IReportHeaderInfo headerInfo, IColumnHeaderInfo[] columnHeaders, out bool hasNestedRows)
        {
            _columnsUsedForNesting = new HashSet<int>();
            hasNestedRows = false;
            var count = 0;
            foreach (var column in columnHeaders)
            {
                if (column.Type == ColumnHeaderType.Nested)
                {
                    hasNestedRows = true;
                    _columnsUsedForNesting.Add(column.Index);
                }
                if (column.IncludeColumn(headerInfo.Filter, true))
                {
                    count++;
                }
            }
            return count;
        }

        public struct RowCounter
        {
            private int _rowCount;

            public RowCounter(int startRow)
            {
                _rowCount = startRow;
            }

            // ReSharper disable once UnusedMethodReturnValue.Local
            public int NextRow() => ++_rowCount;

            public static implicit operator int(RowCounter rowCounter) => rowCounter._rowCount;
        }
    }
}
