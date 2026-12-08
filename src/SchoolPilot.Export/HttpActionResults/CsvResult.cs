

using NodaTime;
using SchoolPilot.Export.Helpers;
using SchoolPilot.Export.Interfaces;
using System.Net;
using System.Runtime.CompilerServices;
using System.Net.Http.Headers;
using System.Web.Http;

[assembly: InternalsVisibleTo("SchoolPilot.Export.Tests")]
namespace SchoolPilot.Export.HttpActionResults
{
    public class CsvResult<TFilter, TEntityData> : IHttpActionResult
          where TFilter : class, IFilter
          where TEntityData : class
    {
        internal readonly string AgencyName;
        internal readonly ICollection<TEntityData> Collection;
        internal readonly ICsvGenerator CsvGenerator;
        internal readonly TFilter Filter;
        internal readonly string RequestedTimeFormatted;
        internal readonly bool IncludeReportHeader;
        internal readonly bool UseDoubleQuotes;
        internal readonly bool AllowEmptyFirstLine;
        internal MemoryStream Stream;
        internal string FileName;

        public CsvResult(string agencyName, ICollection<TEntityData> data,
            ICsvGenerator csvGenerator, TFilter filter,
            DateTime requestedTime, DateTimeZone timeZone, bool includeReportHeader = true, bool useDoubleQuotes = true, bool allowEmptyFirstLine = true)
        {
            if (timeZone != null)
            {
                var zone = new ZonedDateTime(Instant.FromDateTimeUtc(DateTime.SpecifyKind(requestedTime, DateTimeKind.Utc)), timeZone);
                RequestedTimeFormatted = zone.ToString("MM/dd/yyyy h:mm x", null);
            }
            else
            {
                RequestedTimeFormatted = $"{requestedTime:MM/dd/yyyy}";
            }

            AgencyName = agencyName;
            Collection = data;
            CsvGenerator = csvGenerator;
            Filter = filter;
            IncludeReportHeader = includeReportHeader;
            UseDoubleQuotes = useDoubleQuotes;
            AllowEmptyFirstLine = allowEmptyFirstLine;
        }

        public CsvResult(MemoryStream stream, string fileName)
        {
            Stream = stream;
            FileName = fileName;
        }

        public virtual async Task<(MemoryStream Stream, string FileName)> Generate()
        {
            return await CsvGenerator.Generate(AgencyName, RequestedTimeFormatted, Filter, Collection, IncludeReportHeader, UseDoubleQuotes, AllowEmptyFirstLine);
        }

        public async Task<HttpResponseMessage> ExecuteAsync(CancellationToken cancellationToken)
        {
            if (Stream == null || Stream.Length == 0)
            {
                (Stream, FileName) = await Generate();
                FileName = $"{FileName}_{DateTime.Now.Ticks}.csv";
            }

            Stream.Seek(0, SeekOrigin.Begin);

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(Stream)
            };

            response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            response.Content.Headers.ContentLength = Stream.Length;
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = FileName,
                Size = Stream.Length
            };

            return await Task.FromResult(response);
        }
    }
}
