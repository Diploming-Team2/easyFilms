namespace backend.Models
{
    public class Genre
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty; //for url, not an actual slug
        public ICollection<MediaItem> MediaItems { get; set; } = new List<MediaItem>();
    }
}
