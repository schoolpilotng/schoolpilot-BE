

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
    public static class SubmitPaymentProof
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            [Required]
            public string ReferenceCode { get; set; } = string.Empty;

            [Required]
            public SubscriptionPlan Plan { get; set; }

            [Required]
            [Range(1, 100_000_000)]
            public decimal Amount { get; set; }

            public string? BankReference { get; set; }
            public string? Note { get; set; }
            public Guid? ProofAssetId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Guid SubmissionId { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime SubmittedOn { get; set; }

            public Result() : base(HttpStatusCode.Created) { }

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
                var reference = await _readContext.PaymentReferences
                    .FirstOrDefaultAsync(r =>
                        r.AccountId == request.AccountId &&
                        r.Code == request.ReferenceCode.Trim() &&
                        !r.IsDeprecated,
                        ct);

                if (reference == null)
                    return new Result("Invalid or expired payment reference");

                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s =>
                        s.AccountId == request.AccountId && !s.IsDeprecated,
                        ct);

                if (school == null)
                    return new Result("No active school found");

                var studentCount = await _readContext.Students
                    .CountAsync(s =>
                        s.AccountId == request.AccountId &&
                        s.Status == StudentStatus.Active &&
                        !s.IsDeprecated,
                        ct);

                var requiredPlan = PlanPricing.GetRequiredPlanFor(studentCount);

                if ((int)request.Plan < (int)requiredPlan)
                {
                    var requiredInfo = PlanPricing.GetInfo(requiredPlan);
                    return new Result(
                        $"You have {studentCount} students, which requires the " +
                        $"{requiredInfo.DisplayName} plan " +
                        $"(₦{requiredInfo.PricePerTerm:N0}/term). " +
                        $"Please select that plan or higher and resubmit.");
                }

                var chosenInfo = PlanPricing.GetInfo(request.Plan);
                if (chosenInfo.PricePerTerm > 0 && request.Amount < chosenInfo.PricePerTerm)
                {
                    return new Result(
                        $"The {chosenInfo.DisplayName} plan costs ₦{chosenInfo.PricePerTerm:N0}. " +
                        $"The amount you entered (₦{request.Amount:N0}) is less than that.");
                }

                var recentPending = await _readContext.PaymentSubmissions
                    .Where(p =>
                        p.AccountId == request.AccountId &&
                        p.ReferenceCode == request.ReferenceCode.Trim() &&
                        p.Status == PaymentSubmissionStatus.Pending &&
                        !p.IsDeprecated)
                    .OrderByDescending(p => p.CreatedOn)
                    .FirstOrDefaultAsync(ct);

                if (recentPending != null &&
                    recentPending.CreatedOn.HasValue &&
                    recentPending.CreatedOn.Value > DateTime.UtcNow.AddHours(-24))
                {
                    return new Result(
                        "You already have a pending submission. " +
                        "Please wait for us to review it before submitting again.");
                }

                if (request.ProofAssetId.HasValue)
                {
                    var assetExists = await _readContext.StoredFilesMetadatas
                        .AnyAsync(x =>
                            x.Id == request.ProofAssetId.Value &&
                            x.AccountId == request.AccountId &&
                            !x.IsDeprecated,
                            ct);

                    if (!assetExists)
                        return new Result("The proof asset could not be found");
                }

                var submission = new PaymentSubmission
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    SchoolId = school.Id,
                    ReferenceCode = request.ReferenceCode.Trim(),
                    Plan = request.Plan,
                    Amount = request.Amount,
                    BankReference = request.BankReference?.Trim(),
                    Note = request.Note?.Trim(),
                    ProofAssetId = request.ProofAssetId,
                    Status = PaymentSubmissionStatus.Pending,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = DateTime.UtcNow,
                };

                await _writeContext.PaymentSubmissions.AddAsync(submission, ct);
                await _writeContext.SaveChangesAsync(ct);

                Logger.Info(
                    $"Payment submission {submission.Id} for AccountId {request.AccountId} " +
                    $"({request.Plan}, ₦{request.Amount:N0}, {studentCount} students)");

                return new Result
                {
                    SubmissionId = submission.Id,
                    Status = "Pending",
                    SubmittedOn = submission.CreatedOn.Value,
                    Message = "Payment proof submitted. We'll verify within 24 hours.",
                };
            }
        }
    }
}
