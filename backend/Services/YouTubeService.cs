using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using System.Xml;
using backend.DTO.Converters;

namespace backend.Services
{
    public record YouTubeVideoResult(
        string VideoId,
        string Title,
        List<string> SearchTitleCandidates,
        string? Description,
        int DurationSeconds,
        int? ReleaseYear,
        DateOnly? PublishedDate,
        string EmbedUrl,
        string? ThumbnailUrl,
        string? ChannelTitle,
        List<string> Tags,
        bool Embeddable,
        string? License,
        bool IsLikelyCompilation
    );

    public record YouTubeBatchPageResult(
        List<YouTubeVideoResult> Videos,
        string? NextPageToken
    );

    public class YouTubeService
    {
        private static readonly Regex VideoIdRegex = new(@"^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
        private static readonly Regex UrlVideoIdRegex = new(
            @"(?:youtube\.com/(?:watch\?(?:.*&)?v=|embed/|shorts/|live/)|youtu\.be/)([A-Za-z0-9_-]{11})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );
        private static readonly Regex PlaylistUrlRegex = new(
            @"[?&]list=([A-Za-z0-9_-]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );
        private static readonly Regex PlaylistIdRegex = new(@"^[A-Za-z0-9_-]{10,64}$", RegexOptions.Compiled);
        private static readonly Regex CompilationTitleRegex = new(
            @"\b(?:(?:mega|full|classic|cartoon|ultimate|best)?\s*compilation|marathon|best\s+(?:of|moments)|top\s+\d+|\d+\s*(?:hours?|hrs?|minutes?|mins?)\s+of|(?:classic\s+)?cartoons?\s+collection|full\s+episodes|back\s+to\s+back)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );
        private static readonly Regex DescriptionReleaseYearRegex = new(
            @"(?:\(((?:18|19|20)\d{2})\)|\b(?:released|made|produced|from|original(?:ly)?\s+released)\s+(?:in\s+)?((?:18|19|20)\d{2})\b|\b((?:18|19|20)\d{2})\s+(?:cartoon|film|movie|short|animated|terrytoons?|noveltoons?|looney\s+tunes|merrie\s+melodies|disney|fleischer|paramount)\b)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );

        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;
        private readonly ILogger<YouTubeService> _logger;

        public YouTubeService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<YouTubeService> logger)
        {
            _httpClient = httpClient;
            _apiKey = configuration["YouTube:ApiKey"]?.Trim();
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

        public async Task<YouTubeBatchPageResult> SearchVideosAsync(
            string query,
            int maxResults = 15,
            string duration = "long",
            string license = "any",
            string? channelId = null,
            string? pageToken = null,
            CancellationToken ct = default)
        {
            EnsureConfigured();

            var clampedMax = Math.Clamp(maxResults, 1, 50);
            var url =
                $"search?part=id&type=video&videoEmbeddable=true&safeSearch=strict" +
                $"&q={Uri.EscapeDataString(query.Trim())}" +
                $"&maxResults={clampedMax}" +
                $"&videoDuration={Uri.EscapeDataString(duration)}" +
                $"&videoLicense={Uri.EscapeDataString(license)}" +
                $"&key={Uri.EscapeDataString(_apiKey!)}";

            if (!string.IsNullOrWhiteSpace(channelId))
                url += $"&channelId={Uri.EscapeDataString(channelId.Trim())}";

            if (!string.IsNullOrWhiteSpace(pageToken))
                url += $"&pageToken={Uri.EscapeDataString(pageToken.Trim())}";

            var searchResponse = await GetJsonWithErrorCheckAsync<YouTubeSearchResponse>(url, ct);
            if (searchResponse is null || searchResponse.Items.Count == 0)
                return new YouTubeBatchPageResult([], searchResponse?.NextPageToken);

            var ids = searchResponse.Items
                .Select(i => i.Id?.VideoId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Cast<string>()
                .Distinct()
                .ToList();

            var videos = await GetVideosByIdsAsync(ids, ct);
            return new YouTubeBatchPageResult(videos, searchResponse.NextPageToken);
        }

        public async Task<YouTubeBatchPageResult> GetPlaylistVideosAsync(
            string playlistUrlOrId,
            int maxResults = 20,
            string? pageToken = null,
            CancellationToken ct = default)
        {
            EnsureConfigured();

            var playlistId = ExtractPlaylistId(playlistUrlOrId);
            if (string.IsNullOrWhiteSpace(playlistId))
                throw new ArgumentException("Invalid YouTube playlist URL or ID.");

            var clampedMax = Math.Clamp(maxResults, 1, 50);
            var url =
                $"playlistItems?part=contentDetails,snippet" +
                $"&playlistId={Uri.EscapeDataString(playlistId)}" +
                $"&maxResults={clampedMax}" +
                $"&key={Uri.EscapeDataString(_apiKey!)}";

            if (!string.IsNullOrWhiteSpace(pageToken))
                url += $"&pageToken={Uri.EscapeDataString(pageToken.Trim())}";

            var response = await GetJsonWithErrorCheckAsync<YouTubePlaylistItemsResponse>(url, ct);
            if (response is null || response.Items.Count == 0)
                return new YouTubeBatchPageResult([], response?.NextPageToken);

            var ids = response.Items
                .Select(i => i.ContentDetails?.VideoId ?? i.Snippet?.ResourceId?.VideoId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Cast<string>()
                .Distinct()
                .ToList();

            var videos = await GetVideosByIdsAsync(ids, ct);
            return new YouTubeBatchPageResult(videos, response.NextPageToken);
        }

        public async Task<YouTubeVideoResult?> GetVideoByIdAsync(string videoUrlOrId, CancellationToken ct = default)
        {
            EnsureConfigured();

            var videoId = ExtractVideoId(videoUrlOrId);
            if (string.IsNullOrWhiteSpace(videoId))
                return null;

            var videos = await GetVideosByIdsAsync([videoId], ct);
            return videos.FirstOrDefault();
        }

        public async Task<List<YouTubeVideoResult>> GetVideosByIdsAsync(
            IReadOnlyList<string> videoIds,
            CancellationToken ct = default)
        {
            EnsureConfigured();

            if (videoIds.Count == 0)
                return [];

            var results = new List<YouTubeVideoResult>();

            //videos.list accepts up to 50 IDs per 1-unit API call
            foreach (var chunk in videoIds.Chunk(50))
            {
                var idsParam = string.Join(",", chunk);
                var url =
                    $"videos?part=snippet,contentDetails,status" +
                    $"&id={Uri.EscapeDataString(idsParam)}" +
                    $"&key={Uri.EscapeDataString(_apiKey!)}";

                var response = await GetJsonWithErrorCheckAsync<YouTubeVideosResponse>(url, ct);
                if (response is null) continue;

                foreach (var item in response.Items)
                {
                    if (item.Snippet is null || item.Status is null)
                        continue;

                    if (!string.Equals(item.Status.PrivacyStatus, "public", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (string.Equals(item.ContentDetails?.ContentRating?.YtRating, "ytAgeRestricted", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var rawTitle = WebUtility.HtmlDecode(item.Snippet.Title).Trim();
                    var description = string.IsNullOrWhiteSpace(item.Snippet.Description)
                        ? null
                        : item.Snippet.Description.Trim();
                    var durationSeconds = ParseIso8601Duration(item.ContentDetails?.Duration);
                    var (searchTitleCandidates, titleYear) = TmdbService.ExtractPrioritizedMovieTitleCandidates(rawTitle);
                    var descriptionYear = titleYear.HasValue ? null : ExtractReleaseYearFromDescription(description);

                    var publishedDate = item.Snippet.PublishedAt.HasValue
                        ? DateOnly.FromDateTime(item.Snippet.PublishedAt.Value.UtcDateTime)
                        : (DateOnly?)null;

                    var thumbnailUrl = item.Snippet.Thumbnails?.Maxres?.Url
                        ?? item.Snippet.Thumbnails?.Standard?.Url
                        ?? item.Snippet.Thumbnails?.High?.Url
                        ?? item.Snippet.Thumbnails?.Medium?.Url
                        ?? item.Snippet.Thumbnails?.Default?.Url
                        ?? $"https://i.ytimg.com/vi/{item.Id}/hqdefault.jpg";

                    var tags = item.Snippet.Tags?
                        .Select(t => t.Trim())
                        .Where(t => !string.IsNullOrWhiteSpace(t))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Take(10)
                        .ToList() ?? [];

                    var isLikelyCompilation = DetectCompilation(rawTitle, tags);

                    results.Add(new YouTubeVideoResult(
                        VideoId: item.Id,
                        Title: rawTitle,
                        SearchTitleCandidates: searchTitleCandidates,
                        Description: description,
                        DurationSeconds: durationSeconds,
                        // Never use YouTube upload year (publishedDate.Year) as movie release year
                        ReleaseYear: titleYear ?? descriptionYear,
                        PublishedDate: publishedDate,
                        EmbedUrl: $"https://www.youtube.com/embed/{item.Id}",
                        ThumbnailUrl: thumbnailUrl,
                        ChannelTitle: item.Snippet.ChannelTitle?.Trim(),
                        Tags: tags,
                        Embeddable: item.Status.Embeddable,
                        License: item.Status.License,
                        IsLikelyCompilation: isLikelyCompilation
                    ));
                }
            }

            return results;
        }

        public static string? ExtractVideoId(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var trimmed = input.Trim();

            if (VideoIdRegex.IsMatch(trimmed))
                return trimmed;

            var match = UrlVideoIdRegex.Match(trimmed);
            return match.Success ? match.Groups[1].Value : null;
        }

        public static string? ExtractPlaylistId(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var trimmed = input.Trim();

            var urlMatch = PlaylistUrlRegex.Match(trimmed);
            if (urlMatch.Success)
                return urlMatch.Groups[1].Value;

            return PlaylistIdRegex.IsMatch(trimmed) ? trimmed : null;
        }

        private void EnsureConfigured()
        {
            if (!IsConfigured)
                throw new InvalidOperationException(
                    "YouTube Data API v3 is not configured. Set 'YouTube:ApiKey' in User Secrets or environment variables."
                );
        }

        private async Task<T?> GetJsonWithErrorCheckAsync<T>(string relativeUrl, CancellationToken ct)
        {
            using var response = await _httpClient.GetAsync(relativeUrl, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("YouTube API request failed ({Status}): {Body}", (int)response.StatusCode, body);
                throw new HttpRequestException(
                    $"YouTube API returned HTTP {(int)response.StatusCode}. Check API key validity or daily quota.",
                    null,
                    response.StatusCode
                );
            }

            return await response.Content.ReadFromJsonAsync<T>(ct);
        }

        private static int ParseIso8601Duration(string? iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return 0;
            try
            {
                var ts = XmlConvert.ToTimeSpan(iso);
                return ts.TotalSeconds > 0 ? (int)Math.Round(ts.TotalSeconds) : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static bool DetectCompilation(string rawTitle, List<string> tags)
        {
            if (CompilationTitleRegex.IsMatch(rawTitle))
                return true;

            return tags.Any(t =>
                t.Equals("compilation", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("mega compilation", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("cartoon compilation", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("marathon", StringComparison.OrdinalIgnoreCase));
        }

        private static int? ExtractReleaseYearFromDescription(string? description)
        {
            if (string.IsNullOrWhiteSpace(description))
                return null;

            var snippet = description.Length <= 350 ? description : description[..350];
            var match = DescriptionReleaseYearRegex.Match(snippet);
            if (!match.Success)
                return null;

            var yearText = match.Groups[1].Success ? match.Groups[1].Value
                : match.Groups[2].Success ? match.Groups[2].Value
                : match.Groups[3].Value;

            return int.TryParse(yearText, out var parsed) && parsed is >= 1888 and <= 2030
                ? parsed
                : null;
        }
    }
}

