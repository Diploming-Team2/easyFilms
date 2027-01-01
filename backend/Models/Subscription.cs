namespace backend.Models
{
    public class Subscription
    {
        public enum SubscriptionPlan
        {
            Basic,
            Standard,
            Premium
        }

        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; } = null!;

        public SubscriptionPlan Plan { get; set; }
        public int PeriodMonths { get; set; }
        public int Price { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsCancelled { get; set; }
    }
}
