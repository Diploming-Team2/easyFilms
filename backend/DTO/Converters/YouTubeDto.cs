using System.Text.Json.Serialization;

namespace backend.DTO.Converters
{
    public record ImportSingleYouTubeRequest(
        string VideoUrlOrId,
        string MediaType = "Movie",
        int? TmdbId = null,
        bool MarkAsVerified = true
    );

    public class YouTubeSearchResponse
    {
        [JsonPropertyName("nextPageToken")]
        public string? NextPageToken { get; set; }

        [JsonPropertyName("items")]
        public List<YouTubeSearchItem> Items { get; set; } = [];
    }

    public class YouTubeSearchItem
    {
        [JsonPropertyName("id")]
        public YouTubeSearchResourceId? Id { get; set; }
    }

    public class YouTubeSearchResourceId
    {
        [JsonPropertyName("videoId")]
        public string? VideoId { get; set; }
    }

    public class YouTubePlaylistItemsResponse
    {
        [JsonPropertyName("nextPageToken")]
        public string? NextPageToken { get; set; }

        [JsonPropertyName("items")]
        public List<YouTubePlaylistItem> Items { get; set; } = [];
    }

    public class YouTubePlaylistItem
    {
        [JsonPropertyName("contentDetails")]
        public YouTubePlaylistContentDetails? ContentDetails { get; set; }

        [JsonPropertyName("snippet")]
        public YouTubePlaylistSnippet? Snippet { get; set; }
    }

    public class YouTubePlaylistContentDetails
    {
        [JsonPropertyName("videoId")]
        public string? VideoId { get; set; }
    }

    public class YouTubePlaylistSnippet
    {
        [JsonPropertyName("resourceId")]
        public YouTubeSearchResourceId? ResourceId { get; set; }
    }

    public class YouTubeVideosResponse
    {
        [JsonPropertyName("items")]
        public List<YouTubeVideoItem> Items { get; set; } = [];
    }

    public class YouTubeVideoItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("snippet")]
        public YouTubeVideoSnippet? Snippet { get; set; }

        [JsonPropertyName("contentDetails")]
        public YouTubeVideoContentDetails? ContentDetails { get; set; }

        [JsonPropertyName("status")]
        public YouTubeVideoStatus? Status { get; set; }
    }

    public class YouTubeVideoSnippet
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("publishedAt")]
        public DateTimeOffset? PublishedAt { get; set; }

        [JsonPropertyName("channelTitle")]
        public string? ChannelTitle { get; set; }

        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }

        [JsonPropertyName("thumbnails")]
        public YouTubeThumbnails? Thumbnails { get; set; }
    }

    public class YouTubeThumbnails
    {
        [JsonPropertyName("maxres")]
        public YouTubeThumbnail? Maxres { get; set; }

        [JsonPropertyName("standard")]
        public YouTubeThumbnail? Standard { get; set; }

        [JsonPropertyName("high")]
        public YouTubeThumbnail? High { get; set; }

        [JsonPropertyName("medium")]
        public YouTubeThumbnail? Medium { get; set; }

        [JsonPropertyName("default")]
        public YouTubeThumbnail? Default { get; set; }
    }

    public class YouTubeThumbnail
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }

    public class YouTubeVideoContentDetails
    {
        [JsonPropertyName("duration")]
        public string? Duration { get; set; }

        [JsonPropertyName("contentRating")]
        public YouTubeContentRating? ContentRating { get; set; }
    }

    public class YouTubeContentRating
    {
        [JsonPropertyName("ytRating")]
        public string? YtRating { get; set; }
    }

    public class YouTubeVideoStatus
    {
        [JsonPropertyName("uploadStatus")]
        public string? UploadStatus { get; set; }

        [JsonPropertyName("privacyStatus")]
        public string? PrivacyStatus { get; set; }

        [JsonPropertyName("embeddable")]
        public bool Embeddable { get; set; }

        [JsonPropertyName("license")]
        public string? License { get; set; }
    }
}

