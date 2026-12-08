using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Results
{
    public static class GetPublishedTerminalReportStatus
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
        }

        public class Result
        {
            public List<Guid> PublishedStudentIds { get; set; } = new();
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
                var publishedStudentIds = await _readContext.PublishedTerminalReports
                    .Where(r => r.AccountId == request.AccountId
                             && r.ClassId == request.ClassId
                             && r.SchoolSession == request.SchoolSession
                             && r.SchoolTerm == request.SchoolTerm
                             && !r.IsDeprecated)
                    .Select(r => r.StudentId)
                    .Distinct()
                    .ToListAsync(ct);

                return new Result
                {
                    PublishedStudentIds = publishedStudentIds
                };
            }
        }
    }
}