using static backend.Models.Subscription;

namespace backend.Services
{
    public static class SubscriptionPricing
    {
        private static readonly Dictionary<(SubscriptionPlan Plan, int PeriodMonths), int> MonthlyPrices = new()
        {
            [(SubscriptionPlan.Basic, 1)] = 149,
            [(SubscriptionPlan.Basic, 3)] = 134,
            [(SubscriptionPlan.Basic, 12)] = 119,
            [(SubscriptionPlan.Standard, 1)] = 249,
            [(SubscriptionPlan.Standard, 3)] = 224,
            [(SubscriptionPlan.Standard, 12)] = 199,
            [(SubscriptionPlan.Premium, 1)] = 349,
            [(SubscriptionPlan.Premium, 3)] = 314,
            [(SubscriptionPlan.Premium, 12)] = 279
        };

        public static bool IsValidPeriod(int periodMonths) => periodMonths is 1 or 3 or 12;

        public static int GetTotal(SubscriptionPlan plan, int periodMonths) =>
            MonthlyPrices[(plan, periodMonths)] * periodMonths;
    }
}
