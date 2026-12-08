

using SchoolPilot.Export.Interfaces;
using System.Text;

namespace SchoolPilot.Export.Builders
{
    public interface ICsvBuilder
    {
        Task<Stream> BuildAsync<T>(IReportHeaderInfo headerInfo, IEnumerable<T> objects, IColumnHeaderInfo[] columnHeaders, IFilter filter, bool useDoubleQuotes, bool allowEmptyFirstLine) where T : class;
    }

    public class CsvBuilder : ICsvBuilder
    {
        private readonly string _delimiter;

        public CsvBuilder(string delimiter = ",")
        {
            _delimiter = delimiter;
        }

        public async Task<Stream> BuildAsync<T>(IReportHeaderInfo headerInfo, IEnumerable<T> objects, IColumnHeaderInfo[] columnHeaders, IFilter filter, bool useDoubleQuotes, bool allowEmptyFirstLine) where T : class
        {
            var memoryStream = new MemoryStream();
            objects = objects.ToList();

            //Using stringBuilder for large string which contains numeric value and avoid adding E+ value in CSV file.
            var stringBuilder = new StringBuilder();

            var reportHeaders = headerInfo != null
                  ? headerInfo.Title + Environment.NewLine + headerInfo.SubTitle + Environment.NewLine + string.Join(Environment.NewLine, headerInfo.Headers) + Environment.NewLine
                  : "";

            var filteredHeaders = columnHeaders.Where(w => w.IncludeColumn(filter, true)).ToArray();
            var headers = filteredHeaders.Select(s => s.GetTitle(filter).Replace('\n', ' ')).Select(s => Stringify(s, useDoubleQuotes));
            //Using Encoding.UTF8 automatically includes a byte order mark (BOM) and generates a file encoded in UTF-8-BOM
            //instead of UTF-8. BOM for UTF-8 files is not recommended.
            //https://stackoverflow.com/questions/2223882/whats-the-difference-between-utf-8-and-utf-8-without-bom
            using (var streamWriter = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
            {
                if (reportHeaders != "" || reportHeaders == "" && allowEmptyFirstLine)
                {
                    await streamWriter.WriteLineAsync(string.Join(_delimiter, reportHeaders));
                }
                await streamWriter.WriteLineAsync(string.Join(_delimiter, headers));
                foreach (var obj in objects)
                {
                    var values = filteredHeaders.Select(s => Stringify(s.Format(obj), useDoubleQuotes));
                    stringBuilder.Append(string.Join(_delimiter, values));
                    await streamWriter.WriteLineAsync(stringBuilder.ToString());
                    stringBuilder.Clear();
                }
                await streamWriter.FlushAsync();
            }
            memoryStream.Position = 0;
            return memoryStream;
        }

        private static string Stringify(object value, bool useDoubleQuotes)
        {
            if (value == null)
            {
                return string.Empty;
            }

            var result = value.ToString();
            var isNumericOrDateTime = result.All(char.IsDigit) || DateTime.TryParse(result, out _);
            if (!useDoubleQuotes)
            {
                return result;
            }

            // escapes double quotes
            result = result.Replace("\"", "\"\"");

            /*Added '='to consider numeric value as string to avoid showing scientific numbers even after expanding column manually
            Not adding '=' to non numeric string since it will add '=' on CSV as well
            Adding it to dateTime as well to avoid missing 0's from date and should look like 01/01/2021
              */
            return isNumericOrDateTime ? $"=\"{result}\"" : $"\"{result}\"";
        }
    }
}
