

namespace SchoolPilot.Export.Interfaces
{
    public interface IReportHeaderInfo
    {
        List<string> Headers { get; set; }

        string Title { get; set; }

        string SubTitle { get; set; }

        string TableHeader { get; set; }

        string WorkSheetName { get; set; }

        bool IsRepeatingParentColumnsOnNestedRows { get; set; }

        IFilter Filter { get; set; }

        string ToCsv();
    }
}
