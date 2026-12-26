namespace backend.DTO.ActorSubscription
{
    public record ActorSubscriptionDto
    (
        Guid ActorId,
        string Name,
        string? ActorImageUrl,
        List<string> Roles,
        DateTime SubscribedAt
    );
}
