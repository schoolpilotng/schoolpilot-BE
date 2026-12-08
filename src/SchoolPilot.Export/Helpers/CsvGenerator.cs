

using FastMember;
using SchoolPilot.Export.Attributes;
using SchoolPilot.Export.Builders;
using SchoolPilot.Export.Interfaces;
using SchoolPilot.Export.Models;
using System.Reflection;

namespace SchoolPilot.Export.Helpers
{
    public interface ICsvGenerator
    {
        Task<(MemoryStream Stream, string FileName)> Generate<TEntityData, TFilter>(string title, string requestedTimeFormatted,
          TFilter filter, ICollection<TEntityData> collection, bool includeReportHeader, bool useDoubleQuotes, bool allowEmptyFirstLine)
            where TEntityData : class
            where TFilter : IFilter;
    }

    public class CsvGenerator : ICsvGenerator
    {
        private readonly ExportHeadersHelper _exportHeadersHelper;
        private readonly CsvBuilder _builder;

        public CsvGenerator(ExportHeadersHelper exportHeadersHelper)
        {
            _exportHeadersHelper = exportHeadersHelper;
            _builder = new CsvBuilder();
        }

        private async Task<(IReportHeaderInfo HeaderInfo, string FileName)> GenerateHeaderInfo<TEntityData, TFilter>(string title,
            string requestedTimeFormatted, TFilter filter)
            where TEntityData : class
            where TFilter : IFilter
        {
            return await GenerateHeaderInfo(title, requestedTimeFormatted, filter, typeof(TEntityData));
        }

        private static async Task<(IReportHeaderInfo HeaderInfo, string FileName)> GenerateHeaderInfo<TFilter>(string title,
            string requestedTimeFormatted, TFilter filter, Type entityDataType)
            where TFilter : IFilter
        {
            var headerInfo = new ReportHeaderInfo
            {
                Title = title,
                Headers = new List<string>
                {
                    $"Requested: {requestedTimeFormatted}"
                },
                Filter = filter,
                IsRepeatingParentColumnsOnNestedRows = filter is ICanRepeatRowLabelsFilter rFilter && rFilter.RepeatRowLabels
            };

            var fileName = ExtractExportMetaAttributes(entityDataType, headerInfo, filter);

            var filterHeaders = await headerInfo.Filter.FormatAsync();
            headerInfo.Headers.AddRange(filterHeaders);
            return (headerInfo, fileName);
        }

        private static string ExtractFileNameAttribute<TFilter>(Type type, TFilter filter)
            where TFilter : IFilter
        {
            string fileName = null;
            foreach (var customAttribute in type.GetCustomAttributes())
            {
                switch (customAttribute)
                {
                    case FileNameAttribute fileNameAttribute:
                        fileName = fileNameAttribute.FileName;
                        continue;
                }
            }

            if (fileName == null)
            {
                throw new Exception($"File Name Attribute not found on {type.FullName}.");
            }

            return fileName;
        }

        private static string ExtractExportMetaAttributes<TFilter>(Type type, IReportHeaderInfo headerInfo, TFilter filter)
            where TFilter : IFilter
        {
            string fileName = null;
            foreach (var customAttribute in type.GetCustomAttributes())
            {
                switch (customAttribute)
                {
                    case FileNameAttribute fileNameAttribute:
                        fileName = fileNameAttribute.FileName;
                        continue;
                    case DynamicExportNameAttribute reportNameAttribute:
                        var filterAccessor = TypeAccessor.Create(typeof(TFilter));
                        var property = filterAccessor[filter, reportNameAttribute.PropertyName];
                        headerInfo.SubTitle = string.Format(reportNameAttribute.Name, property);
                        headerInfo.WorkSheetName = reportNameAttribute.ShortName ?? headerInfo.SubTitle;
                        break;
                    case ExportNameAttribute reportNameAttribute:
                        headerInfo.SubTitle = reportNameAttribute.Name;
                        headerInfo.WorkSheetName = reportNameAttribute.ShortName ?? reportNameAttribute.Name;
                        break;
                    case ExportTableHeaderAttribute exportTableHeaderAttribute:
                        headerInfo.TableHeader = exportTableHeaderAttribute.TableHeader;
                        continue;
                }
            }

            if (fileName == null)
            {
                throw new Exception($"File Name Attribute not found on {type.FullName}.");
            }

            return fileName;
        }

        public async Task<(MemoryStream Stream, string FileName)> Generate<TEntityData, TFilter>(string title, string requestedTimeFormatted,
          TFilter filter, ICollection<TEntityData> collection, bool includeReportHeader, bool useDoubleQuotes, bool allowEmptyFirstLine)
            where TEntityData : class
            where TFilter : IFilter
        {
            var (headerInfo, fileName) = ((IReportHeaderInfo)null, "");
            if (includeReportHeader)
            {
                (headerInfo, fileName) = await GenerateHeaderInfo<TEntityData, TFilter>(title, requestedTimeFormatted, filter);
            }
            else
            {
                fileName = ExtractFileNameAttribute(typeof(TEntityData), filter);
            }

            var columnHeaders = _exportHeadersHelper.GetHeaders<TEntityData>();
            var stream = await _builder.BuildAsync(headerInfo, collection, columnHeaders, filter, useDoubleQuotes, allowEmptyFirstLine);
            return ((MemoryStream)stream, fileName);
        }
    }
}
