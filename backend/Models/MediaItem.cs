namespace backend.Models
{
    public class MediaItem
    {
        public enum MediaType
        {
            Movie,
            Trailer,
            Series,
            Interview,
            Cartoon,
            Anime
        }
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ShortDescription { get; set; } //movie description in movie card
        public string? FullDescription { get; set; }
        public int DurationInSeconds { get; set; }
        public MediaType Type { get; set; }
        public DateOnly? ReleaseDate { get; set; }
        public DateTime AddedDate { get; set; } = DateTime.UtcNow;
        public string? PosterUrl { get; set; }
        public string? BackdropUrl { get; set; } //movie background image in movie details page
        public string? HlsPlaylistUrl { get; set; }
        public string? OriginalTitle { get; set; }
        public string? Screenplay { get; set; } //scenario
        public string? AgeRating { get; set; }
        public string? ExternalId { get; set; } //archive.org
        public bool IsVerified { get; set; } = false;
        public List<string> Countries { get; set; } = new();
        public List<string> Tags { get; set; } = new();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<Season> Seasons { get; set; } = new List<Season>();
        public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
        public ICollection<Actor> Actors { get; set; } = new List<Actor>();
        public ICollection<Genre> Genres { get; set; } = new List<Genre>();
    }
}
