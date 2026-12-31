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

    public record ArchiveEpisodeFile(
        int SeasonNumber,
        int EpisodeNumber,
        string Title,
        string VideoUrl,
        int? DurationSeconds,
        string FileName
    );

    public record ArchiveSeriesResult(
        string Identifier,
        string Title,
        int? ReleaseYear,
        string Description,
        string FallbackPosterUrl,
        List<ArchiveEpisodeFile> Episodes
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
                    .OrderBy(f => IsLowPriorityDerivative(f.Name) ? 1 : 0)
                    .ThenByDescending(f => long.TryParse(f.Size, out var size) ? size : 0)
                    .FirstOrDefault();

                if (videoFile is null) return null;

                var id = response.Metadata.Identifier;
                var videoUrl = BuildDownloadUrl(id, videoFile.Name);
                var fallbackPosterUrl = $"https://archive.org/services/img/{id}";

                int? year = int.TryParse(response.Metadata.Year, out var parsedYear)
                    ? parsedYear
                    : ExtractYearFromText(response.Metadata.Title) ?? ExtractYearFromText(id);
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

        public async Task<ArchiveSeriesResult?> GetSeriesDetailsAsync(
            string identifier,
            int defaultSeasonNumber = 1,
            CancellationToken ct = default)
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ArchiveMetadataResponse>(
                    $"metadata/{Uri.EscapeDataString(identifier)}",
                    ct
                );

                if (response is null) return null;

                var mp4Files = response.Files
                    .Where(f => f.Name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (mp4Files.Count == 0) return null;

                // Deduplicate derivative copies (e.g. "ep01.mp4" vs "ep01.ia.mp4" or "ep01_512kb.mp4")
                var deduplicated = mp4Files
                    .GroupBy(f => NormalizeMp4Stem(f.Name), StringComparer.OrdinalIgnoreCase)
                    .Select(g => g
                        .OrderBy(f => IsLowPriorityDerivative(f.Name) ? 1 : 0)
                        .ThenByDescending(f => long.TryParse(f.Size, out var size) ? size : 0)
                        .First())
                    .ToList();

                // Exclude trailers/promos/samples if other episode files exist
                var nonPromo = deduplicated
                    .Where(f => !IsPromoOrSample(f.Name))
                    .ToList();

                var candidates = nonPromo.Count > 0 ? nonPromo : deduplicated;

                var id = response.Metadata.Identifier;
                var fallbackPosterUrl = $"https://archive.org/services/img/{id}";
                int? year = int.TryParse(response.Metadata.Year, out var parsedYear)
                    ? parsedYear
                    : ExtractYearFromText(response.Metadata.Title) ?? ExtractYearFromText(id);

                var episodes = BuildEpisodeList(id, candidates, defaultSeasonNumber);
                if (episodes.Count == 0) return null;

                return new ArchiveSeriesResult(
                    Identifier: id,
                    Title: response.Metadata.Title,
                    ReleaseYear: year,
                    Description: ExtractDescription(response.Metadata.Description),
                    FallbackPosterUrl: fallbackPosterUrl,
                    Episodes: episodes
                );
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get series details from Archive.org for identifier: {Identifier}. Status code: {StatusCode}",
                    identifier,
                    ex.StatusCode
                );
                return null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Unexpected error while getting series details for identifier: {Identifier}", identifier);
                return null;
            }
        }

        private static List<ArchiveEpisodeFile> BuildEpisodeList(
            string identifier,
            List<ArchiveFileDto> files,
            int defaultSeasonNumber)
        {
            var ordered = files
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var parsedItems = new List<(ArchiveFileDto File, int? Season, int? Episode, string CleanTitle)>();
            foreach (var file in ordered)
            {
                var (season, episode, cleanTitle) = ParseEpisodeFromFileName(file.Name, defaultSeasonNumber);
                parsedItems.Add((file, season, episode, cleanTitle));
            }

            var result = new List<ArchiveEpisodeFile>();
            var usedKeys = new HashSet<(int Season, int Episode)>();
            var nextFallbackEpBySeason = new Dictionary<int, int>();

            // Assign explicitly parsed episodes first
            foreach (var item in parsedItems.Where(p => p.Episode.HasValue)
                .OrderBy(p => p.Season ?? defaultSeasonNumber)
                .ThenBy(p => p.Episode!.Value))
            {
                var season = item.Season ?? defaultSeasonNumber;
                var episode = item.Episode!.Value;

                if (!usedKeys.Add((season, episode)))
                {
                    episode = GetNextAvailableEpisodeNumber(season, usedKeys, nextFallbackEpBySeason);
                    usedKeys.Add((season, episode));
                }

                result.Add(CreateArchiveEpisodeFile(identifier, item.File, season, episode, item.CleanTitle));
            }

            // Assign remaining files sequentially in alphabetical order
            foreach (var item in parsedItems.Where(p => !p.Episode.HasValue))
            {
                var season = item.Season ?? defaultSeasonNumber;
                var episode = GetNextAvailableEpisodeNumber(season, usedKeys, nextFallbackEpBySeason);
                usedKeys.Add((season, episode));

                result.Add(CreateArchiveEpisodeFile(identifier, item.File, season, episode, item.CleanTitle));
            }

            return result
                .OrderBy(e => e.SeasonNumber)
                .ThenBy(e => e.EpisodeNumber)
                .ToList();
        }

        private static int GetNextAvailableEpisodeNumber(
            int season,
            HashSet<(int Season, int Episode)> usedKeys,
            Dictionary<int, int> counters)
        {
            var next = counters.TryGetValue(season, out var current) ? current : 1;
            while (usedKeys.Contains((season, next)))
                next++;

            counters[season] = next + 1;
            return next;
        }

        private static ArchiveEpisodeFile CreateArchiveEpisodeFile(
            string identifier,
            ArchiveFileDto file,
            int seasonNumber,
            int episodeNumber,
            string cleanTitle)
        {
            int? duration = double.TryParse(
                file.Length,
                System.Globalization.CultureInfo.InvariantCulture,
                out var parsedLen)
                ? (int)parsedLen
                : null;

            var title = string.IsNullOrWhiteSpace(cleanTitle)
                ? $"Episode {episodeNumber}"
                : cleanTitle;

            return new ArchiveEpisodeFile(
                SeasonNumber: seasonNumber,
                EpisodeNumber: episodeNumber,
                Title: title,
                VideoUrl: BuildDownloadUrl(identifier, file.Name),
                DurationSeconds: duration,
                FileName: file.Name
            );
        }

        private static (int? Season, int? Episode, string CleanTitle) ParseEpisodeFromFileName(
            string fullPath,
            int defaultSeasonNumber)
        {
            // Check any folder segment in the path for a season hint (e.g. "Green Acres Season 3/...")
            int? folderSeason = null;
            var lastSlash = fullPath.LastIndexOf('/');
            if (lastSlash > 0)
            {
                var directoryPart = fullPath[..lastSlash];
                var folderMatch = Regex.Match(
                    directoryPart,
                    @"\b(?:Season|Series|S)\s*0?(\d{1,2})\b",
                    RegexOptions.IgnoreCase
                );
                if (folderMatch.Success && int.TryParse(folderMatch.Groups[1].Value, out var parsedFolderSeason))
                    folderSeason = parsedFolderSeason;
            }

            var fileName = lastSlash >= 0 ? fullPath[(lastSlash + 1)..] : fullPath;
            var stem = NormalizeMp4Stem(fileName);
            var fallbackSeason = folderSeason ?? defaultSeasonNumber;

            // Pattern 1: S01E02, s1.e02, S01_E02
            var sxe = Regex.Match(stem, @"\bS0?(\d{1,2})\s*[._-]?\s*E0?(\d{1,3})\b", RegexOptions.IgnoreCase);
            if (sxe.Success &&
                int.TryParse(sxe.Groups[1].Value, out var s1) &&
                int.TryParse(sxe.Groups[2].Value, out var e1) &&
                e1 > 0)
            {
                return (s1, e1, CleanEpisodeTitle(stem[(sxe.Index + sxe.Length)..], stem));
            }

            // Pattern 2: 1x02, 02x10
            var nxm = Regex.Match(stem, @"(?<!\d)0?(\d{1,2})x0?(\d{1,3})(?!\d)", RegexOptions.IgnoreCase);
            if (nxm.Success &&
                int.TryParse(nxm.Groups[1].Value, out var s2) &&
                int.TryParse(nxm.Groups[2].Value, out var e2) &&
                e2 > 0)
            {
                return (s2, e2, CleanEpisodeTitle(stem[(nxm.Index + nxm.Length)..], stem));
            }

            // Pattern 3: Season 1 Episode 2
            var longForm = Regex.Match(
                stem,
                @"\bSeason\s*0?(\d{1,2})\b.*?\b(?:Episode|Episodio|Ep\.?)\s*0?(\d{1,3})\b",
                RegexOptions.IgnoreCase
            );
            if (longForm.Success &&
                int.TryParse(longForm.Groups[1].Value, out var s3) &&
                int.TryParse(longForm.Groups[2].Value, out var e3) &&
                e3 > 0)
            {
                return (s3, e3, CleanEpisodeTitle(stem[(longForm.Index + longForm.Length)..], stem));
            }

            // Pattern 4: NofM / N of M (e.g. "Ken.Burns.The.Civil.War.5of9.The.Universe.Of.Battle")
            var nOfM = Regex.Match(stem, @"(?:^|[._\s-])0?(\d{1,3})\s*of\s*0?(\d{1,3})(?:$|[._\s-])", RegexOptions.IgnoreCase);
            if (nOfM.Success &&
                int.TryParse(nOfM.Groups[1].Value, out var eOf) &&
                int.TryParse(nOfM.Groups[2].Value, out var totalOf) &&
                eOf > 0 && eOf <= totalOf && totalOf <= 500)
            {
                return (fallbackSeason, eOf, CleanEpisodeTitle(stem[(nOfM.Index + nOfM.Length)..], stem));
            }

            // Pattern 5: Episode 02, Episodio 099, Ep 2, Ep.02, E02
            var epOnly = Regex.Match(stem, @"\b(?:Episode|Episodio|Ep\.?|E)\s*0?(\d{1,3})\b", RegexOptions.IgnoreCase);
            if (epOnly.Success &&
                int.TryParse(epOnly.Groups[1].Value, out var e4) &&
                e4 > 0)
            {
                return (fallbackSeason, e4, CleanEpisodeTitle(stem[(epOnly.Index + epOnly.Length)..], stem));
            }

            // Pattern 6: Dash-delimited episode number in middle (e.g. "Green Acres - 076 - Jealousy, English Style - (TV Rip)")
            var middleDashNum = Regex.Match(stem, @"\s+-\s+0?(\d{1,3})(?:\s+-\s+(.*)|\s*$)");
            if (middleDashNum.Success &&
                int.TryParse(middleDashNum.Groups[1].Value, out var eMid) &&
                eMid is > 0 and <= 999)
            {
                return (fallbackSeason, eMid, CleanEpisodeTitle(middleDashNum.Groups[2].Value, stem));
            }

            // Pattern 7: Leading episode number like "01 - Pilot", "000. My Conquest...", or "12 Title"
            var leadingNum = Regex.Match(stem, @"^\s*0?(\d{1,3})(?:\s*[-._)]\s*|\s+)(.*)$");
            if (leadingNum.Success &&
                int.TryParse(leadingNum.Groups[1].Value, out var e5) &&
                e5 is > 0 and <= 500)
            {
                return (fallbackSeason, e5, CleanEpisodeTitle(leadingNum.Groups[2].Value, stem));
            }

            // Pattern 8: Trailing episode number directly after show name (e.g. "Shogun 3", "ShowName_01"),
            // avoiding English phrases like "with a 6" or resolutions like 480/720
            var trailingNum = Regex.Match(stem, @"^(?!.*\b(?:a|an|the|in|on|at|to|of|for|with|and|or)\s+\d+\s*$)(.+?)[_\s-]+0?(\d{1,3})\s*$", RegexOptions.IgnoreCase);
            if (trailingNum.Success &&
                int.TryParse(trailingNum.Groups[2].Value, out var e6) &&
                e6 is > 0 and <= 500 &&
                e6 is not (240 or 360 or 480))
            {
                return (fallbackSeason, e6, CleanEpisodeTitle(string.Empty, stem));
            }

            return (fallbackSeason, null, CleanEpisodeTitle(stem, stem));
        }

        private static string CleanEpisodeTitle(string preferred, string fallback)
        {
            var raw = string.IsNullOrWhiteSpace(preferred) ? fallback : preferred;
            var clean = Regex.Replace(raw, @"\[.*?\]", " ");
            clean = Regex.Replace(clean, @"\(\s*(?:TV\s*Rip|CT|DVD\s*Rip|VHS\s*Rip|Web\s*Rip|HD|SD|Sub|Dub|Espa[nñ]ol.*?)\s*\)", " ", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(1080p|720p|480p|360p|h264|x264|x265|hevc|hd|dvdrip|webrip|tvrip|bluray)\b", " ", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"[_]+", " ");
            clean = Regex.Replace(clean, @"\s+", " ").Trim(' ', '-', '.', ':', '_');
            return clean;
        }

        private static string NormalizeMp4Stem(string fileName)
        {
            var name = Regex.Replace(fileName, @"\.mp4$", string.Empty, RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"\.ia$", string.Empty, RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"_512kb$", string.Empty, RegexOptions.IgnoreCase);
            return name;
        }

        private static bool IsLowPriorityDerivative(string fileName) =>
            fileName.EndsWith(".ia.mp4", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith("_512kb.mp4", StringComparison.OrdinalIgnoreCase);

        private static bool IsPromoOrSample(string fileName) =>
            Regex.IsMatch(fileName, @"\b(trailer|teaser|promo|sample|preview|commercial)\b", RegexOptions.IgnoreCase);

        private static string BuildDownloadUrl(string identifier, string fileName)
        {
            var encodedPath = string.Join("/", fileName.Split('/').Select(Uri.EscapeDataString));
            return $"https://archive.org/download/{Uri.EscapeDataString(identifier)}/{encodedPath}";
        }

        private static int? ExtractYearFromText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var match = Regex.Match(text, @"(?<!\d)((?:19|20)\d{2})(?!\d)");
            return match.Success && int.TryParse(match.Groups[1].Value, out var year) && year <= DateTime.UtcNow.Year + 1
                ? year
                : null;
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
