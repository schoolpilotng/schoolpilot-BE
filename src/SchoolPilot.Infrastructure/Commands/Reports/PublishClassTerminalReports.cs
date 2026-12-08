using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Results;
using SchoolPilot.Infrastructure.Queries.Classes;

namespace SchoolPilot.Infrastructure.Commands.Reports
{
    public static class PublishClassTerminalReports
    {
        public class Command : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }
            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }

            public List<Guid>? StudentIds { get; set; }
        }

        public class Result
        {
            public int PublishedCount { get; set; }
            public int SkippedCount { get; set; }
            public List<Guid> PublishedReportIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Result>
        {
            private readonly SchoolPilotContext _writeContext;
            private readonly IMediator _mediator;

            public Handler(
                SchoolPilotContext writeContext,
                IMediator mediator)
            {
                _writeContext = writeContext;
                _mediator = mediator;
            }

            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var modelsResult = await _mediator.Send(new GetClassTerminalReportModels.Query
                {
                    AccountId = request.AccountId,
                    ClassId = request.ClassId,
                    SchoolSession = request.SchoolSession,
                    SchoolTerm = request.SchoolTerm,
                    StudentIds = request.StudentIds      
                }, ct);

                if (!modelsResult.Reports.Any())
                    throw new InvalidOperationException("No reports to publish.");

                var now = DateTime.UtcNow;
                var publishedIds = new List<Guid>();
                int skipped = 0;

                var studentIds = modelsResult.Reports.Select(r => r.StudentId).ToList();

                var latestVersions = await _writeContext.PublishedTerminalReports
                    .Where(r => r.AccountId == request.AccountId
                             && studentIds.Contains(r.StudentId)
                             && r.SchoolSession == request.SchoolSession
                             && r.SchoolTerm == request.SchoolTerm)
                    .GroupBy(r => r.StudentId)
                    .Select(g => new { StudentId = g.Key, MaxVersion = g.Max(x => x.Version) })
                    .ToDictionaryAsync(x => x.StudentId, x => x.MaxVersion, ct);

                var latestActive = await _writeContext.PublishedTerminalReports
                    .Where(r => r.AccountId == request.AccountId
                             && studentIds.Contains(r.StudentId)
                             && r.SchoolSession == request.SchoolSession
                             && r.SchoolTerm == request.SchoolTerm
                             && !r.IsDeprecated)
                    .GroupBy(r => r.StudentId)
                    .Select(g => g.OrderByDescending(x => x.Version).First())
                    .ToDictionaryAsync(x => x.StudentId, x => x.SnapshotJson, ct);

                foreach (var reportModel in modelsResult.Reports)
                {
                    var newSnapshot = JsonConvert.SerializeObject(reportModel.Model);

                    if (latestActive.TryGetValue(reportModel.StudentId, out var existing)
                        && existing == newSnapshot)
                    {
                        skipped++;
                        continue;
                    }

                    int nextVersion = latestVersions.TryGetValue(reportModel.StudentId, out var v)
                        ? v + 1
                        : 1;

                    reportModel.Model.SchoolIdAsGuid = modelsResult.SchoolId;
                    reportModel.Model.StudentIdAsGuid = reportModel.StudentId;

                    var entity = new PublishedTerminalReport
                    {
                        Id = Guid.NewGuid(),
                        AccountId = request.AccountId,
                        SchoolId = modelsResult.SchoolId,
                        ClassId = request.ClassId,
                        StudentId = reportModel.StudentId,
                        SchoolSession = request.SchoolSession,
                        SchoolTerm = request.SchoolTerm,
                        Version = nextVersion,
                        PublishedAt = now,
                        PublishedByUserId = request.UserId,
                        SnapshotJson = JsonConvert.SerializeObject(reportModel.Model),
                        IsDeprecated = false
                    };

                    _writeContext.PublishedTerminalReports.Add(entity);
                    publishedIds.Add(entity.Id);
                }

                if (!publishedIds.Any())
                {
                    return new Result
                    {
                        PublishedCount = 0,
                        SkippedCount = skipped
                    };
                }

                await _writeContext.SaveChangesAsync(ct);

                return new Result
                {
                    PublishedCount = publishedIds.Count,
                    SkippedCount = skipped,
                    PublishedReportIds = publishedIds
                };
            }
        }
    }
}