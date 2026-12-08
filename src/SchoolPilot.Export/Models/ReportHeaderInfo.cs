
using SchoolPilot.Export.Interfaces;

namespace SchoolPilot.Export.Models
{
    public class ReportHeaderInfo : IReportHeaderInfo
    {
        public ReportHeaderInfo()
        {
            Title = "";
            SubTitle = "";
            WorkSheetName = "";
        }

        public List<string> Headers { get; set; }

        public string Title { get; set; }

        public string SubTitle { get; set; }

        /// <summary>
        /// Optional header for the table, that spans the entire table,
        /// but is not within the first row headers.
        /// </summary>
        public string TableHeader { get; set; }

        public string WorkSheetName { get; set; }

        public IFilter Filter { get; set; }

        public bool IsRepeatingParentColumnsOnNestedRows { get; set; }

        public string ToCsv()
        {
            var csvHeaders = new List<string>
            {
                Escape("School Pilot"),
                Escape(Title),
                Escape(SubTitle)
            };

            csvHeaders.AddRange(Headers);
            return string.Join(Environment.NewLine, csvHeaders);
        }

        private string Escape(string value)
        {
            return $"\"{value}\""; // TODO: need to escape double quotes as well
        }
    }
}
