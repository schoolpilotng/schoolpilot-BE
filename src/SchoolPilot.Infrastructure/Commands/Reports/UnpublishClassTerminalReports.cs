

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Commands.Reports
{
    public static class UnpublishClassTerminalReports
    {
        public class Command : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }
            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }

            public List<Guid>? StudentIds { get; set; }

            public string? Reason { get; set; }
        }

        public class Result
        {
            public int UnpublishedCount { get; set; }
        }

        public class Handler : IRequestHandler<Command, Result>
        {
            private readonly SchoolPilotContext _writeContext;

            public Handler(SchoolPilotContext writeContext)
            {
                _writeContext = writeContext;
            }

            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var query = _writeContext.PublishedTerminalReports
                    .Where(r => r.AccountId == request.AccountId
                             && r.ClassId == request.ClassId
                             && r.SchoolSession == request.SchoolSession
                             && r.SchoolTerm == request.SchoolTerm
                             && !r.IsDeprecated);

                if (request.StudentIds != null && request.StudentIds.Any())
                    query = query.Where(r => request.StudentIds.Contains(r.StudentId));

                var reports = await query.ToListAsync(ct);

                if (!reports.Any())
                    return new Result { UnpublishedCount = 0 };

                var now = DateTime.UtcNow;

                foreach (var report in reports)
                {
                    report.IsDeprecated = true;
                    report.UnpublishedAt = now;
                    report.UnpublishedByUserId = request.UserId;
                    report.UnpublishReason = request.Reason;
                }

                await _writeContext.SaveChangesAsync(ct);

                return new Result { UnpublishedCount = reports.Count };
            }
        }
    }
}
