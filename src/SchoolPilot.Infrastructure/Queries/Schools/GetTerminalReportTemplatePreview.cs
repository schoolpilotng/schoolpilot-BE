using MediatR;
using SchoolPilot.Print.Interfaces;
using SchoolPilot.Print.Model;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetTerminalReportTemplatePreview
    {
        public class Query : IRequest<Result> { }

        public class Result
        {
            public byte[] Content { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly IPrintService _printService;

            public Handler(IPrintService printService)
            {
                _printService = printService;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var model = new TerminalReportPrintModel
                {
                    SchoolName = "OASIS SCHOOL COMPLEX",
                    SchoolAddress = "Police Farm Junction, Ashalaja",
                    SchoolPhone = "+23355240211",
                    SchoolEmail = "oasis@gmail.com",
                    SchoolLogoUrl = null,
                    StudentPhotoUrl = null,

                    Session = "2025/2026",
                    Term = "2nd Term",
                    TotalScore = 0,

                    Title = "TERMINAL PROGRESS REPORT",

                    StudentId = "",
                    StudentName = "",
                    ClassName = "Kindergarten A",
                    NoOnRoll = 0,
                    NextTermBegins = "Wednesday, 22 December, 2021",
                    PromotedTo = "",

                    AttendancePresent = 0,
                    AttendanceOutOf = 0,

                    Conduct = "",
                    Attitude = "",
                    Interest = "",
                    ClassTeacherRemark = "",
                    HeadTeacherRemark = "",

                    Subjects = new(),
                    IsPreview = true,

                    ShowHeader = true,
                    ShowFooter = true,
                    ShowLegend = true,
                    Landscape = false
                };

                var pdfBytes = await _printService.GeneratePdfAsync("TerminalReport", model);
                return new Result { Content = pdfBytes };
            }
        }
    }
}