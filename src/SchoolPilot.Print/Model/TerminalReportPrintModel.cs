namespace SchoolPilot.Print.Model
{
    public class TerminalReportPrintModel
    {
        public string SchoolLogoUrl { get; set; }
        public string SchoolName { get; set; } = "";
        public string SchoolAddress { get; set; } = "";
        public string SchoolPhone { get; set; } = "";
        public string SchoolEmail { get; set; } = "";
        public string StudentPhotoUrl { get; set; }

        public string Session { get; set; } = "";
        public string Term { get; set; } = "";
        public decimal TotalScore { get; set; }

        public decimal Average { get; set; }

        public string AverageDisplay { get; set; } = "";

        public int TotalSubjects { get; set; }

        public string Title { get; set; } = "TERMINAL PROGRESS REPORT";

        public string StudentId { get; set; } = "";
        public string StudentName { get; set; } = "";
        public string ClassName { get; set; } = "";
        public int NoOnRoll { get; set; }
        public string NextTermBegins { get; set; } = "";
        public string PromotedTo { get; set; } = "";

        public int GrandTotal { get; set; }

        public decimal Percentage { get; set; }

        public string PercentageDisplay { get; set; } = "";

        public int OverallGrade { get; set; }

        public string ClassPosition { get; set; }

        public int AttendancePresent { get; set; }
        public int AttendanceOutOf { get; set; }

        public string Conduct { get; set; } = "";
        public string Attitude { get; set; } = "";
        public string Interest { get; set; } = "";
        public string ClassTeacherRemark { get; set; } = "";
        public string HeadTeacherRemark { get; set; } = "";

        public List<TerminalReportSubjectDto> Subjects { get; set; } = new();

        public string ClassTeacherName { get; set; } = "";
        public string ClassTeacherSignatureUrl { get; set; }
        public string HeadTeacherName { get; set; } = "";
        public string HeadTeacherSignatureUrl { get; set; }

        public bool ShowHeader { get; set; } = true;
        public bool ShowFooter { get; set; } = true;
        public bool ShowLegend { get; set; } = true;
        public bool Landscape { get; set; } = false;
        public bool IsPreview { get; set; } = false;

        public Guid StudentIdAsGuid { get; set; }
        public Guid SchoolIdAsGuid { get; set; }

        public List<LegendItem> Legend { get; set; } = new()
        {
            new LegendItem { Label = "Highly Proficient", Range = "80-100" },
            new LegendItem { Label = "Proficient",        Range = "68-79"  },
            new LegendItem { Label = "Developing",        Range = "54-67"  },
            new LegendItem { Label = "Emerging",          Range = "0-53"   },
        };
    }

    public class TerminalReportSubjectDto
    {
        public string SubjectName { get; set; } = "";
        public decimal? ExamScore { get; set; }        
        public decimal? TestScore { get; set; }       
        public decimal? Total { get; set; }            
        public string Position { get; set; } = "";     
        public string Remark { get; set; } = "";       
    }

    public class LegendItem
    {
        public string Label { get; set; }
        public string Range { get; set; }
    }
}