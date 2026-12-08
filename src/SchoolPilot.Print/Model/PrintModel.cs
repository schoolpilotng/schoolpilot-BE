

using SchoolPilot.Common.Interfaces;

namespace SchoolPilot.Print.Model
{
    public class BroadsheetPrintModel
    {
        public string Title { get; set; }
        public string SchoolName { get; set; }
        public string ClassName { get; set; }
        public string Session { get; set; }
        public string Term { get; set; }
        public List<string> SubjectNames { get; set; }
        public List<BroadsheetPrintStudentDto> Students { get; set; }
        public bool ShowHeader { get; set; } = true;
        public bool ShowFooter { get; set; } = true;
        public bool Landscape { get; set; } = false;
    }

    public class BroadsheetPrintStudentDto : IClassRankable
    {
        public int SerialNumber { get; set; }
        public string StudentName { get; set; }
        public List<decimal?> SubjectScores { get; set; }
        public int TotalSubjects { get; set; }
        public decimal TotalScore { get; set; }
        public decimal TotalObtainable { get; set; }
        public decimal Average { get; set; }
        public decimal Percentage { get; set; }
        public string ResultStatus { get; set; }
        public int? Position { get; set; }
        public string? PositionText { get; set; }
    }
}
