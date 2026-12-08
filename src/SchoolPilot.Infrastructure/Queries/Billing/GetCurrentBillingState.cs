using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Constants;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Billing;

namespace SchoolPilot.Infrastructure.Queries.Billing
{
    public static class GetCurrentBillingState
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        public class Result
        {
            public Guid AccountId { get; set; }

            public SubscriptionPlan CurrentPlan { get; set; }
            public string CurrentPlanName { get; set; } = string.Empty;
            public SubscriptionStatus Status { get; set; }
            public BillingCycle BillingCycle { get; set; }
            public DateTime? TrialEndsOn { get; set; }
            public DateTime? PaidUntil { get; set; }
            public decimal CurrentPlanPricePerTerm { get; set; }
            public int CurrentPlanStudentCap { get; set; }

            public int CurrentStudentCount { get; set; }
            public bool IsOverCurrentPlanCap { get; set; }

            public SubscriptionPlan RecommendedPlan { get; set; }
            public string RecommendedPlanName { get; set; } = string.Empty;
            public decimal RecommendedPricePerTerm { get; set; }
            public bool ShouldUpgrade { get; set; }

            public DateTime? NextRenewalOn { get; set; }
            public SubscriptionPlan NextRenewalPlan { get; set; }
            public string NextRenewalPlanName { get; set; } = string.Empty;
            public decimal NextRenewalAmount { get; set; }

            public List<PlanOptionDto> PlanOptions { get; set; } = new();
        }

        public class PlanOptionDto
        {
            public SubscriptionPlan Plan { get; set; }
            public string Name { get; set; } = string.Empty;
            public int StudentMin { get; set; }
            public int StudentMax { get; set; }
            public decimal PricePerTerm { get; set; }
            public List<string> Features { get; set; } = new();
            public bool IsRecommended { get; set; }
            public bool IsCurrent { get; set; }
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
                var sub = await _readContext.SchoolSubscriptions
                    .FirstOrDefaultAsync(
                        s => s.AccountId == request.AccountId && !s.IsDeprecated,
                        ct);

                if (sub == null)
                {
                    sub = new SchoolSubscription
                    {
                        AccountId = request.AccountId,
                        Plan = SubscriptionPlan.Starter,
                        Status = SubscriptionStatus.Trial,
                        BillingCycle = BillingCycle.Term,
                        TrialEndsOn = DateTime.UtcNow.AddDays(14),
                    };
                }

                var studentCount = await _readContext.Students
                    .CountAsync(
                        s => s.AccountId == request.AccountId
                          && s.Status == StudentStatus.Active
                          && !s.IsDeprecated,
                        ct);

                var recommendedPlan = PlanPricing.GetRequiredPlanFor(studentCount);
                var recommendedInfo = PlanPricing.GetInfo(recommendedPlan);
                var currentInfo = PlanPricing.GetInfo(sub.Plan);

                var isOverCap = studentCount > currentInfo.StudentMax;
                var shouldUpgrade =
                    isOverCap || (int)recommendedPlan > (int)sub.Plan;

                var renewalDate = sub.Status == SubscriptionStatus.Trial
                    ? sub.TrialEndsOn
                    : sub.PaidUntil;

                var planOptions = PlanPricing.SelfServePlans
                    .Select(p => new PlanOptionDto
                    {
                        Plan = p.Plan,
                        Name = p.DisplayName,
                        StudentMin = p.StudentMin,
                        StudentMax = p.StudentMax,
                        PricePerTerm = p.PricePerTerm,
                        Features = p.Features.ToList(),
                        IsCurrent = p.Plan == sub.Plan,
                        IsRecommended = p.Plan == recommendedPlan,
                    })
                    .ToList();

                return new Result
                {
                    AccountId = request.AccountId,

                    CurrentPlan = sub.Plan,
                    CurrentPlanName = currentInfo.DisplayName,
                    CurrentPlanPricePerTerm = currentInfo.PricePerTerm,
                    CurrentPlanStudentCap = currentInfo.StudentMax,
                    Status = sub.Status,
                    BillingCycle = sub.BillingCycle,
                    TrialEndsOn = sub.TrialEndsOn,
                    PaidUntil = sub.PaidUntil,

                    CurrentStudentCount = studentCount,
                    IsOverCurrentPlanCap = isOverCap,

                    RecommendedPlan = recommendedPlan,
                    RecommendedPlanName = recommendedInfo.DisplayName,
                    RecommendedPricePerTerm = recommendedInfo.PricePerTerm,
                    ShouldUpgrade = shouldUpgrade,

                    NextRenewalOn = renewalDate,
                    NextRenewalPlan = recommendedPlan,
                    NextRenewalPlanName = recommendedInfo.DisplayName,
                    NextRenewalAmount = recommendedInfo.PricePerTerm,

                    PlanOptions = planOptions,
                };
            }
        }
    }
}