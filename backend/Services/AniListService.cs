using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using backend.DTO.Converters;
using backend.Models;

namespace backend.Services
{
    public record AniListGenreResult(string Name, string Slug);

    public record AniListPersonResult(
        int AniListId,
        string Name,
        string? ImageUrl,
        ActorRole Role,
        string? Bio,
        string? Nationality,
        DateOnly? BirthDate,
        DateOnly? StartOfCareer,
        DateOnly? EndOfCareer
    );

    public record AniListAnimeResult(
        int AniListId,
        string Title,
        string? OriginalTitle,
        string? Description,
        int? DurationInSeconds,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? Screenplay,
        List<string> Countries,
        List<AniListGenreResult> Genres,
        List<string> Tags,
        List<AniListPersonResult> People
    );

    public class AniListService
    {
        private const string MediaFieldsFragment = """
            id
            format
            title {
              romaji
              english
              native
            }
            description(asHtml: false)
            duration
            startDate {
              year
              month
              day
            }
            countryOfOrigin
            coverImage {
              extraLarge
              large
            }
            bannerImage
            genres
            tags {
              name
              rank
              isGeneralSpoiler
              isMediaSpoiler
            }
            staff(perPage: 15) {
              edges {
                role
                node {
                  id
                  name { full }
                  image { large }
                  description(asHtml: false)
                  homeTown
                  dateOfBirth { year month day }
                  dateOfDeath { year month day }
                  yearsActive
                }
              }
            }
            characters(perPage: 10, sort: [ROLE, FAVOURITES_DESC]) {
              edges {
                voiceActors(language: JAPANESE) {
                  id
                  name { full }
                  image { large }
                  description(asHtml: false)
                  homeTown
                  dateOfBirth { year month day }
                  dateOfDeath { year month day }
                  yearsActive
                }
              }
            }
            """;

        private static readonly string SearchAnimeQuery = $$"""
            query ($search: String!) {
              Page(page: 1, perPage: 5) {
                media(type: ANIME, search: $search, isAdult: false) {
                  {{MediaFieldsFragment}}
                }
              }
            }
            """;

        private static readonly string GetAnimeByIdQuery = $$"""
            query ($id: Int!) {
              Media(id: $id, type: ANIME, isAdult: false) {
                {{MediaFieldsFragment}}
              }
            }
            """;

        // Aligns AniList genres with TMDB canonical Name/Slug values to prevent duplicates in Genres table
        private static readonly Dictionary<string, (string Name, string Slug)> CanonicalGenreMap =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Action"] = ("Action", "action"),
                ["Adventure"] = ("Adventure", "adventure"),
                ["Animation"] = ("Animation", "animation"),
                ["Comedy"] = ("Comedy", "comedy"),
                ["Drama"] = ("Drama", "drama"),
                ["Fantasy"] = ("Fantasy", "fantasy"),
                ["Horror"] = ("Horror", "horror"),
                ["Music"] = ("Music", "music"),
                ["Mystery"] = ("Mystery", "mystery"),
                ["Romance"] = ("Romance", "romance"),
                ["Sci-Fi"] = ("Science Fiction", "science-fiction"),
                ["Thriller"] = ("Thriller", "thriller"),
                ["Mecha"] = ("Mecha", "mecha"),
                ["Psychological"] = ("Psychological", "psychological"),
                ["Slice of Life"] = ("Slice of Life", "slice-of-life"),
                ["Sports"] = ("Sports", "sports"),
                ["Supernatural"] = ("Supernatural", "supernatural"),
                ["Mahou Shoujo"] = ("Mahou Shoujo", "mahou-shoujo")
            };

        private static readonly Regex HtmlTagRegex = new("<.*?>", RegexOptions.Compiled);
        private static readonly Regex SpoilerRegex = new(@"~!.*?!~", RegexOptions.Compiled | RegexOptions.Singleline);
        private static readonly Regex SocialMarkdownLinkRegex = new(
            @"\[(?:Twitter|X|Facebook|Instagram|YouTube|TikTok|Website|Official\s*Site|Blog|Wiki(?:\s*\([^)]*\))?|Wikipedia|MAL|ANN|Pixiv|Profile|Agency|Weibo|Bilibili|Threads|Bluesky)\]\([^\)]+\)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );
        private static readonly Regex MarkdownLinkRegex = new(@"\[([^\]]+)\]\([^\)]+\)", RegexOptions.Compiled);
        private static readonly Regex SocialOnlyLineRegex = new(
            @"^\s*(?:(?:Twitter|X|Facebook|Instagram|YouTube|TikTok|Website|Official\s*Site|Blog|Wiki(?:\s*\([^)]*\))?|Wikipedia|MAL|ANN|Pixiv|Profile|Agency|Weibo|Bilibili)\s*[|/·•,-]?\s*)+$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        private readonly HttpClient _httpClient;
        private readonly ILogger<AniListService> _logger;

        public AniListService(HttpClient httpClient, ILogger<AniListService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<AniListAnimeResult?> FindAnimeDetailsAsync(
            string title,
            int? year = null,
            bool isEpisodic = false,
            CancellationToken ct = default)
        {
            var (cleanTitle, extractedYear) = CleanTitleAndYear(title, year);
            if (string.IsNullOrWhiteSpace(cleanTitle) || cleanTitle.Length < 2)
                return null;

            var response = await PostGraphQlAsync<AniListPageData>(
                SearchAnimeQuery,
                new { search = cleanTitle },
                ct
            );

            var candidates = response?.Data?.Page?.Media;
            if (candidates is null || candidates.Count == 0)
                return null;

            var best = PickBestCandidate(candidates, cleanTitle, extractedYear, isEpisodic);
            return best is null ? null : MapToResult(best);
        }

        public async Task<AniListAnimeResult?> GetAnimeDetailsByIdAsync(
            int aniListId,
            CancellationToken ct = default)
        {
            var response = await PostGraphQlAsync<AniListSingleMediaData>(
                GetAnimeByIdQuery,
                new { id = aniListId },
                ct
            );

            var media = response?.Data?.Media;
            return media is null ? null : MapToResult(media);
        }

        private async Task<AniListGraphQlResponse<TData>?> PostGraphQlAsync<TData>(
            string query,
            object variables,
            CancellationToken ct)
        {
            var payload = new { query, variables };

            for (var attempt = 0; attempt < 2; attempt++)
            {
                using var response = await _httpClient.PostAsJsonAsync(string.Empty, payload, ct);

                if (response.StatusCode == HttpStatusCode.NotFound)
                    return null;

                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt == 0)
                {
                    var retrySeconds = 3;
                    if (response.Headers.TryGetValues("Retry-After", out var values) &&
                        int.TryParse(values.FirstOrDefault(), out var parsedRetry))
                    {
                        retrySeconds = Math.Clamp(parsedRetry, 1, 10);
                    }

                    _logger.LogWarning("AniList rate limit hit (429). Retrying after {Seconds}s.", retrySeconds);
                    await Task.Delay(TimeSpan.FromSeconds(retrySeconds), ct);
                    continue;
                }

                response.EnsureSuccessStatusCode();

                // Respect remaining rate-limit budget gently during batch runs
                if (response.Headers.TryGetValues("X-RateLimit-Remaining", out var remValues) &&
                    int.TryParse(remValues.FirstOrDefault(), out var remaining) &&
                    remaining <= 2)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), ct);
                }

                return await response.Content.ReadFromJsonAsync<AniListGraphQlResponse<TData>>(ct);
            }

            return null;
        }

        private static AniListMediaDto? PickBestCandidate(
            List<AniListMediaDto> candidates,
            string cleanTitle,
            int? year,
            bool isEpisodic)
        {
            var queryTokens = Tokenize(cleanTitle);
            if (queryTokens.Count == 0)
                return null;

            AniListMediaDto? bestMatch = null;
            double bestScore = 0;

            foreach (var candidate in candidates)
            {
                var candidateTitles = new[]
                {
                    candidate.Title?.English,
                    candidate.Title?.Romaji
                }.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();

                if (candidateTitles.Count == 0)
                    continue;

                double titleScore = 0;
                foreach (var t in candidateTitles)
                {
                    var tokens = Tokenize(t!);
                    if (tokens.Count == 0) continue;

                    var overlap = queryTokens.Intersect(tokens, StringComparer.OrdinalIgnoreCase).Count();
                    var score = (2.0 * overlap) / (queryTokens.Count + tokens.Count);
                    if (score > titleScore)
                        titleScore = score;
                }

                if (titleScore < 0.4)
                    continue;

                var totalScore = titleScore;

                // Bonus for matching year (±1)
                if (year.HasValue && candidate.StartDate?.Year is int startYear)
                {
                    if (Math.Abs(startYear - year.Value) <= 1)
                        totalScore += 0.25;
                }

                // Prefer episodic TV/OVA/ONA for multi-file Archive.org packs, and MOVIE/OVA/SPECIAL for single files
                if (isEpisodic && candidate.Format is "TV" or "TV_SHORT" or "OVA" or "ONA")
                    totalScore += 0.15;
                else if (!isEpisodic && candidate.Format is "MOVIE" or "OVA" or "SPECIAL")
                    totalScore += 0.08;

                if (totalScore > bestScore)
                {
                    bestScore = totalScore;
                    bestMatch = candidate;
                }
            }

            return bestMatch;
        }

        private static AniListAnimeResult MapToResult(AniListMediaDto media)
        {
            var title = !string.IsNullOrWhiteSpace(media.Title?.English)
                ? media.Title.English.Trim()
                : !string.IsNullOrWhiteSpace(media.Title?.Romaji)
                    ? media.Title.Romaji.Trim()
                    : media.Title?.Native?.Trim() ?? $"AniList #{media.Id}";

            var originalTitle = !string.IsNullOrWhiteSpace(media.Title?.Native)
                ? media.Title.Native.Trim()
                : media.Title?.Romaji?.Trim();

            var description = CleanDescription(media.Description);
            var releaseDate = ParseFuzzyDate(media.StartDate);
            var posterUrl = media.CoverImage?.ExtraLarge ?? media.CoverImage?.Large;
            var backdropUrl = media.BannerImage ?? posterUrl;

            var countries = MapCountry(media.CountryOfOrigin) is string country
                ? new List<string> { country }
                : new List<string> { "Japan" };

            var genres = new List<AniListGenreResult> { new("Animation", "animation") };
            foreach (var rawGenre in media.Genres)
            {
                var mapped = MapGenre(rawGenre);
                if (mapped is not null && !genres.Any(g => g.Slug == mapped.Slug))
                    genres.Add(mapped);
            }

            var tags = media.Tags
                .Where(t => !t.IsMediaSpoiler && !t.IsGeneralSpoiler && !string.IsNullOrWhiteSpace(t.Name))
                .OrderByDescending(t => t.Rank ?? 0)
                .Select(t => t.Name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(9)
                .ToList();

            if (!tags.Any(t => t.Equals("anime", StringComparison.OrdinalIgnoreCase)))
                tags.Insert(0, "anime");

            var people = new List<AniListPersonResult>();
            var writers = new List<string>();

            if (media.Characters?.Edges is not null)
            {
                foreach (var edge in media.Characters.Edges)
                {
                    if (edge?.VoiceActors is not { } voiceActors)
                        continue;

                    foreach (var va in voiceActors)
                    {
                        if (va is null || va.Id <= 0 || string.IsNullOrWhiteSpace(va.Name?.Full)) continue;
                        people.Add(MapPerson(va, ActorRole.VoiceActor));
                    }
                }
            }

            if (media.Staff?.Edges is not null)
            {
                foreach (var edge in media.Staff.Edges)
                {
                    if (edge.Node is null || edge.Node.Id <= 0 || string.IsNullOrWhiteSpace(edge.Node.Name?.Full))
                        continue;

                    var roleText = edge.Role ?? string.Empty;
                    if (roleText.Contains("Director", StringComparison.OrdinalIgnoreCase) &&
                        !roleText.Contains("Art Director", StringComparison.OrdinalIgnoreCase) &&
                        !roleText.Contains("Sound Director", StringComparison.OrdinalIgnoreCase) &&
                        !roleText.Contains("Animation Director", StringComparison.OrdinalIgnoreCase))
                    {
                        people.Add(MapPerson(edge.Node, ActorRole.Director));
                    }
                    else if (roleText.Contains("Producer", StringComparison.OrdinalIgnoreCase))
                    {
                        people.Add(MapPerson(edge.Node, ActorRole.Producer));
                    }

                    if (roleText.Contains("Script", StringComparison.OrdinalIgnoreCase) ||
                        roleText.Contains("Screenplay", StringComparison.OrdinalIgnoreCase) ||
                        roleText.Contains("Series Composition", StringComparison.OrdinalIgnoreCase) ||
                        roleText.Contains("Original Creator", StringComparison.OrdinalIgnoreCase))
                    {
                        writers.Add(edge.Node.Name.Full.Trim());
                    }
                }
            }

            var distinctWriters = writers.Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList();
            var screenplay = distinctWriters.Count > 0 ? string.Join(", ", distinctWriters) : null;

            return new AniListAnimeResult(
                AniListId: media.Id,
                Title: title,
                OriginalTitle: originalTitle,
                Description: description,
                DurationInSeconds: media.Duration is > 0 ? media.Duration.Value * 60 : null,
                ReleaseDate: releaseDate,
                PosterUrl: posterUrl,
                BackdropUrl: backdropUrl,
                Screenplay: screenplay,
                Countries: countries,
                Genres: genres,
                Tags: tags,
                People: people
            );
        }

        private static AniListPersonResult MapPerson(AniListStaffNodeDto node, ActorRole role)
        {
            var bio = CleanStaffBio(node.Description);
            var birthDate = ParseFuzzyDate(node.DateOfBirth);
            var deathDate = ParseFuzzyDate(node.DateOfDeath);

            DateOnly? startOfCareer = null;
            DateOnly? endOfCareer = null;

            if (node.YearsActive is { Count: > 0 })
            {
                if (node.YearsActive[0] is int startYear and >= 1900 and <= 2100)
                    startOfCareer = new DateOnly(startYear, 1, 1);

                if (node.YearsActive.Count > 1 && node.YearsActive[1] is int endYear and >= 1900 and <= 2100)
                    endOfCareer = new DateOnly(endYear, 1, 1);
            }

            endOfCareer ??= deathDate;

            if (startOfCareer.HasValue && endOfCareer.HasValue && endOfCareer.Value < startOfCareer.Value)
                endOfCareer = null;

            return new AniListPersonResult(
                AniListId: node.Id,
                Name: node.Name!.Full!.Trim(),
                ImageUrl: node.Image?.Large,
                Role: role,
                Bio: bio,
                Nationality: ExtractNationalityFromHomeTown(node.HomeTown),
                BirthDate: birthDate,
                StartOfCareer: startOfCareer,
                EndOfCareer: endOfCareer
            );
        }

        private static AniListGenreResult? MapGenre(string rawGenre)
        {
            if (string.IsNullOrWhiteSpace(rawGenre)) return null;

            var trimmed = rawGenre.Trim();
            if (trimmed.Equals("Hentai", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("Ecchi", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (CanonicalGenreMap.TryGetValue(trimmed, out var mapped))
                return new AniListGenreResult(mapped.Name, mapped.Slug);

            var slug = Regex.Replace(trimmed.ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(slug))
                return null;

            return new AniListGenreResult(trimmed, slug);
        }

        private static string? MapCountry(string? isoCode) =>
            isoCode?.Trim().ToUpperInvariant() switch
            {
                "JP" => "Japan",
                "CN" => "China",
                "KR" => "South Korea",
                "TW" => "Taiwan",
                _ => null
            };

        private static string? ExtractNationalityFromHomeTown(string? homeTown)
        {
            if (string.IsNullOrWhiteSpace(homeTown)) return null;

            var lastPart = homeTown
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .LastOrDefault();

            if (string.IsNullOrWhiteSpace(lastPart)) return null;

            var cleaned = Regex.Replace(lastPart, @"\s*[\[\(].*?[\]\)]", "").Trim(' ', '.');
            if (string.IsNullOrWhiteSpace(cleaned)) return null;

            return cleaned.ToUpperInvariant() switch
            {
                "USA" or "US" or "UNITED STATES OF AMERICA" => "United States",
                "UK" or "ENGLAND" or "SCOTLAND" => "United Kingdom",
                _ => cleaned
            };
        }

        private static DateOnly? ParseFuzzyDate(AniListFuzzyDateDto? fuzzy)
        {
            if (fuzzy?.Year is not int year || year is < 1800 or > 2100)
                return null;

            var month = Math.Clamp(fuzzy.Month ?? 1, 1, 12);
            var maxDay = DateTime.DaysInMonth(year, month);
            var day = Math.Clamp(fuzzy.Day ?? 1, 1, maxDay);

            return new DateOnly(year, month, day);
        }

        private static string? CleanStaffBio(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            // Remove social/wiki markdown links before generic markdown cleanup
            var stripped = SocialMarkdownLinkRegex.Replace(raw, string.Empty);
            var cleaned = CleanDescription(stripped);
            if (string.IsNullOrWhiteSpace(cleaned)) return null;

            var lines = cleaned
                .Split('\n')
                .Select(l => l.Trim(' ', '|', '/', '·', '•'))
                .Where(l => !string.IsNullOrWhiteSpace(l) && !SocialOnlyLineRegex.IsMatch(l))
                .ToList();

            var result = string.Join("\n\n", lines).Trim();
            return result.Length >= 10 ? result : null;
        }

        private static string? CleanDescription(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var text = WebUtility.HtmlDecode(raw).Replace("\r\n", "\n").Replace('\r', '\n');
            text = SpoilerRegex.Replace(text, string.Empty);
            text = Regex.Replace(text, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            text = HtmlTagRegex.Replace(text, string.Empty);
            text = MarkdownLinkRegex.Replace(text, "$1");
            text = text.Replace("__", string.Empty).Replace("**", string.Empty);
            text = Regex.Replace(text, @"\(Source:.*?\)", string.Empty, RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"[ \t]+", " ");
            text = Regex.Replace(text, @"\n{3,}", "\n\n").Trim();

            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        private static (string CleanTitle, int? Year) CleanTitleAndYear(string title, int? year)
        {
            var clean = WebUtility.HtmlDecode(title).Trim();

            if (!year.HasValue)
            {
                var yearMatch = Regex.Match(clean, @"\b((?:19|20)\d{2})\b");
                if (yearMatch.Success && int.TryParse(yearMatch.Groups[1].Value, out var parsedYear))
                    year = parsedYear;
            }

            clean = Regex.Replace(clean, @"\[.*?\]", " ");
            clean = Regex.Replace(clean, @"\(.*?\)", " ");
            clean = Regex.Replace(
                clean,
                @"\b(1080p|720p|480p|4k|hd|bluray|bdrip|dvdrip|webrip|subbed|dubbed|eng\s*sub|english\s*sub|english\s*dub|raw|ova|movie|full\s*movie)\b",
                " ",
                RegexOptions.IgnoreCase
            );
            clean = Regex.Replace(clean, @"\b(?:19|20)\d{2}\b", " ");
            clean = Regex.Replace(clean, @"_+", " ");
            clean = Regex.Replace(clean, @"[""«»]", string.Empty);
            clean = Regex.Replace(clean, @"\s+", " ").Trim(' ', '-', ':', ',');

            return (clean, year);
        }

        private static HashSet<string> Tokenize(string text) =>
            Regex.Matches(text.ToLowerInvariant(), @"[a-z0-9]+")
                .Select(m => m.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}

