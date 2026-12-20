using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class Review
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; } = null!;
        public Guid MediaItemId { get; set; }
        public MediaItem MediaItem { get; set; } = null!;

        [MaxLength(2000)]
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
