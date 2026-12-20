namespace backend.Models
{
    public class UserActorSubscription
    {
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; } = null!;

        public Guid ActorId { get; set; }
        public Actor Actor { get; set; } = null!;

        public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;
    }
}
