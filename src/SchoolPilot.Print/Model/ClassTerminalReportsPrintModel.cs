

namespace SchoolPilot.Print.Model
{
    public class ClassTerminalReportsPrintModel
    {
        public string Title { get; set; } = "TERMINAL PROGRESS REPORTS";
        public string SchoolName { get; set; }
        public string ClassName { get; set; }
        public string Session { get; set; }
        public string Term { get; set; }

        public List<TerminalReportPrintModel> Reports { get; set; } = new();

        public bool ShowHeader { get; set; } = true;
        public bool ShowFooter { get; set; } = true;
        public bool ShowLegend { get; set; } = true;
        public bool Landscape { get; set; } = false;
    }
}
