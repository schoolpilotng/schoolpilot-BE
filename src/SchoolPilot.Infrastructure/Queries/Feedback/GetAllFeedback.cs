using MediatR;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Feedback
{
    public static class GetAllFeedback
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            public int Page { get; set; } = 1;
            public int PageLength { get; set; } = 20;

            public FeedbackAndSupport? Type { get; set; }

            public FeedbackStatus? Status { get; set; }
        }

        public class Result : PagedResult<Model> { }

        public class Model
        {
            public Guid Id { get; set; }
            public Guid AccountId { get; set; }
            public string AccountName { get; set; }
            public Guid SubmittedByUserId { get; set; }
            public string SubmittedByName { get; set; }
            public string SubmittedByEmail { get; set; }

            public FeedbackAndSupport Type { get; set; }
            public FeedbackStatus Status { get; set; }

            public string Title { get; set; }
            public string Description { get; set; }
            public string? PageUrl { get; set; }
            public string? Severity { get; set; }

            public string? InternalNotes { get; set; }
            public string? PublicReply { get; set; }

            public Guid? ResolvedByUserId { get; set; }
            public DateTime? ResolvedOn { get; set; }

            public DateTime? CreatedOn { get; set; }
            public DateTime? ModifiedOn { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var query =
                    from f in _context.SupportAndFeedbacks
                    join u in _context.Users on f.SubmittedByUserId equals u.Id
                    join a in _context.Accounts on f.AccountId equals a.Id
                    where !f.IsDeprecated
                    select new Model
                    {
                        Id = f.Id,
                        AccountId = f.AccountId,
                        AccountName = a.Name,
                        SubmittedByUserId = f.SubmittedByUserId,
                        SubmittedByName = (u.FirstName + " " + u.LastName).Trim(),
                        SubmittedByEmail = u.Email,
                        Type = f.Type,
                        Status = f.Status,
                        Title = f.Title,
                        Description = f.Description,
                        PageUrl = f.PageUrl,
                        Severity = f.Severity,
                        InternalNotes = f.InternalNotes,
                        PublicReply = f.PublicReply,
                        ResolvedByUserId = f.ResolvedByUserId,
                        ResolvedOn = f.ResolvedOn,
                        CreatedOn = f.CreatedOn,
                        ModifiedOn = f.ModifiedOn,
                    };

                if (request.Type.HasValue)
                    query = query.Where(m => m.Type == request.Type.Value);

                if (request.Status.HasValue)
                    query = query.Where(m => m.Status == request.Status.Value);

                query = query.OrderByDescending(m => m.CreatedOn);

                var paged = await query.ToPageResultsAsync(request);

                return new Result
                {
                    Items = paged.Items,
                    ItemCount = paged.ItemCount,
                };
            }
        }
    }
}