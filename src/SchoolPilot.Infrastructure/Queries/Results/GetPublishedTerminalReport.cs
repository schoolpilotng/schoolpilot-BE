using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Data.Context;
using SchoolPilot.Print.Model;

namespace SchoolPilot.Infrastructure.Queries.Results
{
    public static class GetPublishedTerminalReport
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }
            public Guid PublishedReportId { get; set; }
        }

        public class Result
        {
            public TerminalReportPrintModel Report { get; set; } = new();
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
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

                return new Result { Report = model };
            }
        }
    }
}