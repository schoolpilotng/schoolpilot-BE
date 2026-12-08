

using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Print.Interfaces;
using SchoolPilot.Print.Model;

namespace SchoolPilot.Infrastructure.Queries.Results
{
    public static class DownloadPublishedTerminalReport
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }
            public Guid PublishedReportId { get; set; }
        }

        public class Result
        {
            public byte[] Content { get; set; } = Array.Empty<byte>();
            public string FileName { get; set; } = "report.pdf";
            public string ContentType { get; set; } = "application/pdf";
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IPrintService _printService;

            public Handler(
                ReadSchoolPilotContext readContext,
                IPrintService printService)
            {
                _readContext = readContext;
                _printService = printService;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var report = await _readContext.PublishedTerminalReports
                    .Where(r => r.Id == request.PublishedReportId
                             && r.AccountId == request.AccountId
                             && !r.IsDeprecated)
                    .FirstOrDefaultAsync(ct)
                    ?? throw new UnauthorizedAccessException("Report not found or not available.");

                var userAffiliationId = await _readContext.UserAffiliations
                    .Where(x => x.AccountId == request.AccountId
                             && x.UserId == request.UserId
                             && !x.IsDeprecated)
                    .Select(x => (Guid?)x.Id)
                    .FirstOrDefaultAsync(ct);

                if (userAffiliationId == null)
                    return new Result();

                var isGuardian = await _readContext.Students
                    .AnyAsync(g => g.AccountId == request.AccountId
                                && g.Id == report.StudentId
                                && g.GuardianId == userAffiliationId, ct);

                if (!isGuardian)
                    throw new UnauthorizedAccessException("Not authorised to view this report.");

                var model = JsonConvert.DeserializeObject<TerminalReportPrintModel>(report.SnapshotJson)
                            ?? throw new InvalidOperationException("Report snapshot is invalid.");

                var pdfBytes = await _printService.GenerateBatchPdfAsync(
                    "ClassTerminalReports",
                    new ClassTerminalReportsPrintModel
                    {
                        Title = $"Terminal Progress Report — {model.StudentName}",
                        SchoolName = model.SchoolName,
                        ClassName = model.ClassName,
                        Session = model.Session,
                        Term = model.Term,
                        Reports = new List<TerminalReportPrintModel> { model },
                        ShowHeader = true,
                        ShowFooter = true,
                        ShowLegend = true,
                        Landscape = false
                    },
                    new List<TerminalReportPrintModel> { model },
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
                    false);

                var fileName = BuildFileName(model, report.SchoolSession, report.SchoolTerm);

                return new Result
                {
                    Content = pdfBytes,
                    FileName = fileName
                };
            }

            private static string BuildFileName(
                TerminalReportPrintModel model,
                SchoolSessions session,
                SchoolTerms term)
            {
                var safeName = string.Join("_",
                    (model.StudentName ?? "Student").Split(
                        Path.GetInvalidFileNameChars(),
                        StringSplitOptions.RemoveEmptyEntries));

                return $"{safeName}_{term.GetEnumDescription()}_{session.GetEnumDescription()}.pdf"
                    .Replace(" ", "_");
            }
        }
    }
}
