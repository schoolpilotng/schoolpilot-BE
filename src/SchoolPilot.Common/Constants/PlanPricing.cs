

using SchoolPilot.Common.Enums;

namespace SchoolPilot.Common.Constants
{
    public static class PlanPricing
    {
        public static readonly Dictionary<SubscriptionPlan, PlanInfo> Plans = new()
        {
            [SubscriptionPlan.Starter] = new PlanInfo
            {
                Plan = SubscriptionPlan.Starter,
                DisplayName = "Starter",
                StudentMin = 0,
                StudentMax = 100,
                PricePerTerm = 25_000m,
                Features = new[]
                {
                    "Up to 100 students",
                    "Unlimited teachers",
                    "Attendance tracking",
                    "Report cards",
                    "Bulk student import",
                },
            },
            [SubscriptionPlan.Standard] = new PlanInfo
            {
                Plan = SubscriptionPlan.Standard,
                DisplayName = "Standard",
                StudentMin = 101,
                StudentMax = 400,
                PricePerTerm = 60_000m,
                Features = new[]
                {
                    "Up to 400 students",
                    "Everything in Starter",
                    "Advanced reporting",
                    "Parent portal access",
                    "Priority support",
                },
            },
            [SubscriptionPlan.Premium] = new PlanInfo
            {
                Plan = SubscriptionPlan.Premium,
                DisplayName = "Premium",
                StudentMin = 401,
                StudentMax = 1000,
                PricePerTerm = 120_000m,
                Features = new[]
                {
                    "Up to 1000 students",
                    "Everything in Standard",
                    "Custom branding",
                    "API access",
                    "24/7 support",
                },
            },
            [SubscriptionPlan.Enterprise] = new PlanInfo
            {
                Plan = SubscriptionPlan.Enterprise,
                DisplayName = "Enterprise",
                StudentMin = 1001,
                StudentMax = int.MaxValue,
                PricePerTerm = 0m, 
                Features = new[]
                {
                    "Unlimited students",
                    "Everything in Premium",
                    "Dedicated onboarding",
                    "SLA",
                    "Custom pricing",
                },
            },
        };

        public static SubscriptionPlan GetRequiredPlanFor(int studentCount)
        {
            foreach (var info in Plans.Values.OrderBy(p => p.StudentMin))
            {
                if (studentCount >= info.StudentMin && studentCount <= info.StudentMax)
                    return info.Plan;
            }
            return SubscriptionPlan.Enterprise;
        }

        public static PlanInfo GetInfo(SubscriptionPlan plan) =>
            Plans.TryGetValue(plan, out var info) ? info : Plans[SubscriptionPlan.Starter];

        public static IEnumerable<PlanInfo> SelfServePlans =>
            Plans.Values
                .Where(p => p.Plan != SubscriptionPlan.Enterprise)
                .OrderBy(p => (int)p.Plan);
    }

    public class PlanInfo
    {
        public SubscriptionPlan Plan { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public int StudentMin { get; set; }
        public int StudentMax { get; set; }
        public decimal PricePerTerm { get; set; }
        public string[] Features { get; set; } = Array.Empty<string>();
    }
}
