using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Billing
{
    public static class GetPendingPaymentSubmissions
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AdminUserId { get; set; }

            [JsonIgnore]
            public Guid AccountId { get; set; }

            public bool AllAccounts { get; set; }

            public PaymentSubmissionStatus? Status { get; set; }
        }

        public class Result
        {
            public List<SubmissionRow> Items { get; set; } = new();
        }

        public class SubmissionRow
        {
            public Guid Id { get; set; }
            public Guid AccountId { get; set; }
            public Guid SchoolId { get; set; }
            public string SchoolName { get; set; } = string.Empty;
            public string ReferenceCode { get; set; } = string.Empty;
            public string Plan { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public string? BankReference { get; set; }
            public string? Note { get; set; }
            public Guid? ProofAssetId { get; set; }
            public string Status { get; set; }
            public DateTime? SubmittedOn { get; set; }
            public DateTime? ReviewedOn { get; set; }
            public string? ReviewerNote { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext context)
            {
                _readContext = context;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var query =
                    from p in _readContext.PaymentSubmissions
                    join s in _readContext.Schools on p.SchoolId equals s.Id
                    where !p.IsDeprecated
                    select new { p, s };

                if (!request.AllAccounts)
                {
                    query = query.Where(x => x.p.AccountId == request.AccountId);
                }
                else
                {
                    var adminStatusFilter =
                        request.Status ?? PaymentSubmissionStatus.Pending;
                    query = query.Where(x => x.p.Status == adminStatusFilter);
                }

                if (request.Status.HasValue && !request.AllAccounts)
                {
                    query = query.Where(x => x.p.Status == request.Status.Value);
                }

                var rows = await query
                    .OrderByDescending(x => x.p.CreatedOn)
                    .Select(x => new SubmissionRow
                    {
                        Id = x.p.Id,
                        AccountId = x.p.AccountId,
                        SchoolId = x.p.SchoolId,
                        SchoolName = x.s.SchoolName ?? "Unknown",
                        ReferenceCode = x.p.ReferenceCode,
                        Plan = x.p.Plan.ToString(),
                        Amount = x.p.Amount,
                        BankReference = x.p.BankReference,
                        Note = x.p.Note,
                        ProofAssetId = x.p.ProofAssetId,
                        Status = x.p.Status.GetEnumDescription(),
                        SubmittedOn = x.p.CreatedOn,
                        ReviewedOn = x.p.ReviewedOn,
                        ReviewerNote = x.p.ReviewerNote,
                    })
                    .ToListAsync(ct);

                return new Result { Items = rows };
            }
        }
    }
}