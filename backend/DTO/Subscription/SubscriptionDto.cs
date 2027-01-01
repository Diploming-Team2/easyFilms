namespace backend.DTO.Subscription
{
    public record SubscriptionDto
    (
        string Plan,
        int PeriodMonths,
        int Price,
        DateTime StartedAt,
        DateTime ExpiresAt,
        bool IsCancelled
    );
}
