using MediatR;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Feedback
{
    public static class GetMyFeedback
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserId { get; set; }

            public int Page { get; set; } = 1;
            public int PageLength { get; set; } = 20;
        }

        public class Result : PagedResult<Model> { }

        public class Model
        {
            public Guid Id { get; set; }
            public FeedbackAndSupport Type { get; set; }
            public FeedbackStatus Status { get; set; }

            public string Title { get; set; }
            public string Description { get; set; }
            public string? PageUrl { get; set; }
            public string? Severity { get; set; }

            public string? PublicReply { get; set; }

            public DateTime? CreatedOn { get; set; }
            public DateTime? ResolvedOn { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var query =
                    from f in _context.SupportAndFeedbacks
                    where !f.IsDeprecated
                       && f.SubmittedByUserId == request.UserId
                       && f.AccountId == request.AccountId
                    select new Model
                    {
                        Id = f.Id,
                        Type = f.Type,
                        Status = f.Status,
                        Title = f.Title,
                        Description = f.Description,
                        PageUrl = f.PageUrl,
                        Severity = f.Severity,
                        PublicReply = f.PublicReply,
                        CreatedOn = f.CreatedOn,
                        ResolvedOn = f.ResolvedOn,
                    };

                var paged = await query
                    .OrderByDescending(m => m.CreatedOn)
                    .ToPageResultsAsync(request);

                return new Result
                {
                    Items = paged.Items,
                    ItemCount = paged.ItemCount,
                };
            }
        }
    }
}