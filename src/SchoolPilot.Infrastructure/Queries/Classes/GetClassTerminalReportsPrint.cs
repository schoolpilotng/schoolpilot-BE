using MediatR;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Print.Interfaces;
using SchoolPilot.Print.Model;

namespace SchoolPilot.Infrastructure.Queries.Classes
{
    public static class GetClassTerminalReportsPrint
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }

            public List<Guid>? StudentIds { get; set; }
        }

        public class StudentIdsRequest
        {
            public List<Guid>? StudentIds { get; set; }
        }

        public class Result
        {
            public byte[] Content { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly IMediator _mediator;
            private readonly IPrintService _printService;

            public Handler(IMediator mediator, IPrintService printService)
            {
                _mediator = mediator;
                _printService = printService;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var modelsResult = await _mediator.Send(new GetClassTerminalReportModels.Query
                {
                    AccountId = request.AccountId,
                    ClassId = request.ClassId,
                    SchoolSession = request.SchoolSession,
                    SchoolTerm = request.SchoolTerm,
                    StudentIds = request.StudentIds
                }, ct);

                var reports = modelsResult.Reports.Select(r => r.Model).ToList();

                var batch = new ClassTerminalReportsPrintModel
                {
                    Title = $"Terminal Progress Reports — {modelsResult.ClassName}",
                    SchoolName = reports.FirstOrDefault()?.SchoolName ?? "",
                    ClassName = modelsResult.ClassName,
                    Session = request.SchoolSession.GetEnumDescription(),
                    Term = request.SchoolTerm.GetEnumDescription(),
                    Reports = reports,
                    ShowHeader = true,
                    ShowFooter = true,
                    ShowLegend = true,
                    Landscape = false
                };

                var pdfBytes = await _printService.GenerateBatchPdfAsync(
                    "ClassTerminalReports",
                    batch,
                    batch.Reports,
                    (parent, oneReport) => new ClassTerminalReportsPrintModel
                    {
                        Title = parent.Title,
                        SchoolName = parent.SchoolName,
                        ClassName = parent.ClassName,
                        Session = parent.Session,
                        Term = parent.Term,
                        Reports = new List<TerminalReportPrintModel> { oneReport },
                        ShowHeader = parent.ShowHeader,
                        ShowFooter = parent.ShowFooter,
                        ShowLegend = parent.ShowLegend,
                        Landscape = parent.Landscape
                    },
                    batch.Landscape);

                return new Result { Content = pdfBytes };
            }
        }

    }
}