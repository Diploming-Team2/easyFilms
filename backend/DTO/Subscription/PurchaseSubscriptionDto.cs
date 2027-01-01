namespace backend.DTO.Subscription
{
    public class PurchaseSubscriptionDto
    {
        public string Plan { get; set; } = string.Empty;
        public int PeriodMonths { get; set; }
    }
}
