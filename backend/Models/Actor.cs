namespace backend.Models
{
    public class Actor
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? Nationality { get; set; }
        public string? ProfileImageUrl { get; set; }

        public DateOnly? StartOfCareer { get; set; }
        public DateOnly? EndOfCareer { get; set; }
        public DateOnly? BirthDate { get; set; }
        public ICollection<MediaItem> MediaItems { get; set; } = new List<MediaItem>();
    }
}
