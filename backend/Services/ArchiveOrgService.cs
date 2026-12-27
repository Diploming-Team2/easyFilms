using backend.DTO.Converters;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace backend.Services
{
    public enum ArchiveSortBy
    {
        Downloads,
        Date
    }

    public record ArchiveMovieResult(
        string Identifier,
        string Title,
        int? ReleaseYear,
        string Description,
        string VideoUrl,
        string FallbackPosterUrl,
        int? DurationSeconds
    );

    public class ArchiveOrgService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ArchiveOrgService> _logger;

        public ArchiveOrgService(HttpClient httpClient, ILogger<ArchiveOrgService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public Task<List<ArchiveMovieDoc>> SearchFeatureFilmsAsync(
            int count = 20,
            int page = 1,
            ArchiveSortBy sortBy = ArchiveSortBy.Downloads) =>
            SearchByCollectionAsync("feature_films", topic: null, count: count, page: page, sortBy: sortBy);

        public async Task<List<ArchiveMovieDoc>> SearchByCollectionAsync(
            string? collection = "feature_films",
            string? topic = null,
            int count = 20,
            int page = 1,
            ArchiveSortBy sortBy = ArchiveSortBy.Downloads)
        {
            var queryParts = new List<string> { "mediatype:(movies)" };

            if (!string.IsNullOrWhiteSpace(collection))
                queryParts.Add($"collection:({collection.Trim()})");

            if (!string.IsNullOrWhiteSpace(topic))
                queryParts.Add($"subject:(\"{topic.Trim()}\")");

            var sortQuery = sortBy switch
            {
                ArchiveSortBy.Date => "sort[]=date+desc&sort[]=downloads+desc",
                _ => "sort[]=downloads+desc"
            };

            var q = Uri.EscapeDataString(string.Join(" AND ", queryParts));
            var url = $"advancedsearch.php?q={q}&fl[]=identifier,title,year,description&{sortQuery}&rows={count}&page={page}&output=json";

            try
            {
                var result = await _httpClient.GetFromJsonAsync<ArchiveSearchResponse>(url);
                return result?.Response.Docs ?? [];
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to search Archive.org (collection: {Collection}, topic: {Topic}). Status code: {StatusCode}",
                    collection,
                    topic,
                    ex.StatusCode
                );
                return [];
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while searching Archive.org (collection: {Collection}, topic: {Topic})",
                    collection,
                    topic
                );
                return [];
            }
        }

        public async Task<ArchiveMovieResult?> GetMovieDetailsAsync(string identifier)
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ArchiveMetadataResponse>(
                    $"metadata/{Uri.EscapeDataString(identifier)}"
                );

                if (response is null) return null;

                var videoFile = response.Files
                    .Where(f => f.Name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(f => long.TryParse(f.Size, out var size) ? size : 0)
                    .FirstOrDefault();

                if (videoFile is null) return null;

                var id = response.Metadata.Identifier;
                var videoUrl = $"https://archive.org/download/{id}/{Uri.EscapeDataString(videoFile.Name)}";
                var fallbackPosterUrl = $"https://archive.org/services/img/{id}";

                int? year = int.TryParse(response.Metadata.Year, out var parsedYear) ? parsedYear : null;
                int? duration = double.TryParse(videoFile.Length, System.Globalization.CultureInfo.InvariantCulture, out var parsedLen)
                    ? (int)parsedLen
                    : null;

                return new ArchiveMovieResult(
                    Identifier: id,
                    Title: response.Metadata.Title,
                    ReleaseYear: year,
                    Description: ExtractDescription(response.Metadata.Description),
                    VideoUrl: videoUrl,
                    FallbackPosterUrl: fallbackPosterUrl,
                    DurationSeconds: duration
                );
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to get movie details from Archive.org for identifier: {Identifier}. Status code: {StatusCode}", identifier, ex.StatusCode);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while getting movie details for identifier: {Identifier}", identifier);
                return null;
            }
        }

        private static string ExtractDescription(JsonElement? element)
        {
            var raw = element switch
            {
                { ValueKind: JsonValueKind.String } el => el.GetString() ?? string.Empty,
                { ValueKind: JsonValueKind.Array } el => string.Join("\n", el.EnumerateArray().Select(x => x.GetString())),
                _ => string.Empty
            };

            var noHtml = Regex.Replace(raw, "<.*?>", " ");
            return Regex.Replace(WebUtility.HtmlDecode(noHtml), @"\s+", " ").Trim();
        }
    }
}
