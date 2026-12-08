
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Constants;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Billing;
using SchoolPilot.Data.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Billing
{
    public static class ReviewPaymentSubmission
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AdminUserId { get; set; }

            [Required]
            public Guid SubmissionId { get; set; }

            [Required]
            public bool Approve { get; set; }

            public string? ReviewerNote { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Guid SubmissionId { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime? PaidUntil { get; set; }
            public SubscriptionPlan? Plan { get; set; }

            public Result() : base(HttpStatusCode.OK) { }
            public Result(string message) : base(message) { }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _writeContext;
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(
                ReadWriteSchoolPilotContext writeContext,
                ReadSchoolPilotContext readContext)
            {
                _writeContext = writeContext;
                _readContext = readContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var submission = await _writeContext.PaymentSubmissions
                    .FirstOrDefaultAsync(x =>
                        x.Id == request.SubmissionId && !x.IsDeprecated,
                        ct);

                if (submission == null)
                    return new Result("Payment submission not found");

                if (submission.Status != PaymentSubmissionStatus.Pending)
                    return new Result(
                        $"This submission has already been {submission.Status}");

                if (!request.Approve)
                {
                    submission.Status = PaymentSubmissionStatus.Rejected;
                    submission.ReviewedByUserId = request.AdminUserId;
                    submission.ReviewedOn = DateTime.UtcNow;
                    submission.ReviewerNote = request.ReviewerNote?.Trim();
                    submission.ModifiedOn = DateTime.UtcNow;

                    await _writeContext.SaveChangesAsync(ct);

                    Logger.Info(
                        $"Payment submission {submission.Id} rejected by {request.AdminUserId}");

                    return new Result
                    {
                        SubmissionId = submission.Id,
                        Status = "Rejected",
                        Message = "Submission rejected.",
                    };
                }

                var subscription = await _writeContext.SchoolSubscriptions
                    .FirstOrDefaultAsync(x =>
                        x.AccountId == submission.AccountId && !x.IsDeprecated,
                        ct);

                if (subscription == null)
                {
                    subscription = new SchoolSubscription
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = submission.AccountId,
                        SchoolId = submission.SchoolId,
                        Plan = submission.Plan,
                        Status = SubscriptionStatus.Active,
                        BillingCycle = BillingCycle.Term,
                        TrialEndsOn = DateTime.UtcNow,
                        PaidUntil = DateTime.UtcNow.AddMonths(3),      
                        LastPaymentOn = DateTime.UtcNow,
                        LastPaymentAmount = submission.Amount,
                        CreatedOn = DateTime.UtcNow,
                        ModifiedOn = DateTime.UtcNow,
                    };

                    await _writeContext.SchoolSubscriptions.AddAsync(subscription, ct);
                }
                else
                {
                    var baseDate =
                        subscription.PaidUntil.HasValue &&
                        subscription.PaidUntil.Value > DateTime.UtcNow
                            ? subscription.PaidUntil.Value
                            : DateTime.UtcNow;

                    var extension = GetCycleLength(subscription.BillingCycle);

                    subscription.Plan = submission.Plan;
                    subscription.Status = SubscriptionStatus.Active;
                    subscription.PaidUntil = baseDate.Add(extension);
                    subscription.LastPaymentOn = DateTime.UtcNow;
                    subscription.LastPaymentAmount = submission.Amount;
                    subscription.ModifiedOn = DateTime.UtcNow;
                }

                submission.Status = PaymentSubmissionStatus.Verified;
                submission.ReviewedByUserId = request.AdminUserId;
                submission.ReviewedOn = DateTime.UtcNow;
                submission.ReviewerNote = request.ReviewerNote?.Trim();
                submission.ModifiedOn = DateTime.UtcNow;

                await _writeContext.SaveChangesAsync(ct);

                var studentCount = await _readContext.Students
                    .CountAsync(s =>
                        s.AccountId == submission.AccountId &&
                        s.Status == StudentStatus.Active &&
                        !s.IsDeprecated,
                        ct);

                var planInfo = PlanPricing.GetInfo(submission.Plan);


                if (studentCount > planInfo.StudentMax)
                {
                    Logger.Warn(
                        $"GRACE PERIOD: Account {submission.AccountId} verified " +
                        $"on plan {submission.Plan} but has {studentCount} students " +
                        $"(cap: {planInfo.StudentMax}). Will require upgrade next renewal.");
                }
                else
                {
                    Logger.Info(
                        $"Verified Account {submission.AccountId} on {submission.Plan} " +
                        $"with {studentCount} students (cap: {planInfo.StudentMax}).");
                }

                Logger.Info(
                    $"Payment submission {submission.Id} verified by {request.AdminUserId}. " +
                    $"Account {submission.AccountId} activated on {subscription.Plan} " +
                    $"until {subscription.PaidUntil:u}");

                return new Result
                {
                    SubmissionId = submission.Id,
                    Status = "Verified",
                    Plan = subscription.Plan,
                    PaidUntil = subscription.PaidUntil,
                    Message = $"Subscription activated until {subscription.PaidUntil:dd MMM yyyy}",
                };
            }

            private static TimeSpan GetCycleLength(BillingCycle cycle) =>
                cycle switch
                {
                    BillingCycle.Term => TimeSpan.FromDays(90),     
                    BillingCycle.Year => TimeSpan.FromDays(365),
                    _ => TimeSpan.FromDays(90),
                };
        }
    }
}
