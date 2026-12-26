using backend.DTO.Converters;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace backend.Services
{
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

        public ArchiveOrgService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<ArchiveMovieDoc>> SearchFeatureFilmsAsync(int count = 20, int page = 1)
        {
            var url = $"advancedsearch.php?q=collection:(feature_films)+AND+mediatype:(movies)" +
                      $"&fl[]=identifier,title,year,description&rows={count}&page={page}&output=json";

            var result = await _httpClient.GetFromJsonAsync<ArchiveSearchResponse>(url);
            return result?.Response.Docs ?? [];
        }

        public async Task<ArchiveMovieResult?> GetMovieDetailsAsync(string identifier)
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