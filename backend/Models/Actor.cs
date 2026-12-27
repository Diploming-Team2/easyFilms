using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public enum ActorRole
    {
        Actor,
        Producer,
        VoiceActor,
        Director
    }
    public class Actor
    {
        public Guid Id { get; set; }
        [MaxLength(300)]
        public string Name { get; set; } = string.Empty;
        [MaxLength(300)]
        public string? ShortBio { get; set; }
        public string? FullBio { get; set; }
        public double? Rating { get; set; }
        public string? Nationality { get; set; }
        public string? ActorImageUrl { get; set; }
        public string? ExternalId { get; set; } // "tmdb:12345"
        public DateOnly? StartOfCareer { get; set; }
        public DateOnly? EndOfCareer { get; set; }
        public DateOnly? BirthDate { get; set; }
        public DateTime? LastEnrichedAt { get; set; }
        public List<ActorRole> Roles { get; set; } = new();
        public ICollection<UserActorSubscription> Subscribers { get; set; } = new List<UserActorSubscription>();
        public ICollection<MediaItem> MediaItems { get; set; } = new List<MediaItem>();
    }
}
