using backend.DTOs;
using backend.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace backend.Services
{
    public record TmdbPersonResult(int TmdbId, string Name, string? ImageUrl, ActorRole Role);
    public record TmdbGenreResult(string Name, string Slug);

    public record TmdbPersonDetailsResult(
        int TmdbId,
        string Name,
        string? Biography,
        DateOnly? BirthDate,
        DateOnly? DeathDate,
        string? PlaceOfBirth,
        string? CountryOfBirth,
        string? ProfileUrl,
        string? WikidataId,
        DateOnly? EarliestCreditDate
    );

    public record TmdbTvSeasonSummaryResult(
        int SeasonNumber,
        string Name,
        string? Overview,
        int? EpisodeCount,
        DateOnly? AirDate
    );

    public record TmdbTvResult(
        int TmdbId,
        string Title,
        string? OriginalTitle,
        string? Tagline,
        string? Overview,
        int? EpisodeDurationInSeconds,
        DateOnly? FirstAirDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? Screenplay,
        string? AgeRating,
        List<string> Countries,
        List<TmdbGenreResult> Genres,
        List<string> Tags,
        List<TmdbPersonResult> People,
        List<TmdbTvSeasonSummaryResult> Seasons
    );

    public record TmdbTvEpisodeResult(
        int EpisodeNumber,
        string Name,
        string? Overview,
        int? DurationInSeconds,
        DateOnly? AirDate,
        string? ThumbnailUrl
    );

    public record TmdbTvSeasonDetailsResult(
        int SeasonNumber,
        string Name,
        string? Overview,
        DateOnly? AirDate,
        List<TmdbTvEpisodeResult> Episodes
    );

    public record TmdbMovieResult(
        int TmdbId,
        string Title,
        string? OriginalTitle,
        string? Tagline,
        string? Overview,
        int? DurationInSeconds,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? Screenplay,
        string? AgeRating,
        List<string> Countries,
        List<TmdbGenreResult> Genres,
        List<string> Tags,
        List<TmdbPersonResult> People
    );
    public class TmdbService
    {
        private const string PosterBaseUrl = "https://image.tmdb.org/t/p/w500";
        private const string BackdropBaseUrl = "https://image.tmdb.org/t/p/w1280";
        private const string StillBaseUrl = "https://image.tmdb.org/t/p/w780";

        private readonly HttpClient _httpClient;

        public TmdbService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        private static readonly Dictionary<int, (string Slug, string EnName)> TmdbGenreMap = new()
        {
            [28] = ("action", "Action"),
            [12] = ("adventure", "Adventure"),
            [16] = ("animation", "Animation"),
            [35] = ("comedy", "Comedy"),
            [80] = ("crime", "Crime"),
            [99] = ("documentary", "Documentary"),
            [18] = ("drama", "Drama"),
            [10751] = ("family", "Family"),
            [14] = ("fantasy", "Fantasy"),
            [36] = ("history", "History"),
            [27] = ("horror", "Horror"),
            [10402] = ("music", "Music"),
            [9648] = ("mystery", "Mystery"),
            [10749] = ("romance", "Romance"),
            [878] = ("science-fiction", "Science Fiction"),
            [10770] = ("tv-movie", "TV Movie"),
            [53] = ("thriller", "Thriller"),
            [10752] = ("war", "War"),
            [37] = ("western", "Western"),
            // TMDB TV-specific genres
            [10759] = ("action-adventure", "Action & Adventure"),
            [10762] = ("kids", "Kids"),
            [10763] = ("news", "News"),
            [10764] = ("reality", "Reality"),
            [10765] = ("sci-fi-fantasy", "Sci-Fi & Fantasy"),
            [10766] = ("soap", "Soap"),
            [10767] = ("talk", "Talk"),
            [10768] = ("war-politics", "War & Politics")
        };

        private static TmdbGenreResult MapGenre(TmdbGenreDto dto)
        {
            if (TmdbGenreMap.TryGetValue(dto.Id, out var mapped))
                return new TmdbGenreResult(mapped.EnName, mapped.Slug);

            //backup
            var fallbackSlug = Regex.Replace(dto.Name.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(fallbackSlug))
                fallbackSlug = $"genre-{dto.Id}";

            return new TmdbGenreResult(dto.Name.Trim(), fallbackSlug);
        }

        public async Task<TmdbMovieResult?> FindMovieDetailsAsync(string title, int? year = null)
        {
            var (cleanTitle, extractedYear) = CleanTitleAndYear(title, year);
            if (string.IsNullOrWhiteSpace(cleanTitle)) return null;

            var searchUrl = $"search/movie?query={Uri.EscapeDataString(cleanTitle)}&include_adult=false&language=en-US";
            if (extractedYear.HasValue)
                searchUrl += $"&year={extractedYear.Value}";

            var searchResult = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(searchUrl);
            var match = searchResult?.Results.FirstOrDefault();

            if (match is null && extractedYear.HasValue)
            {
                searchResult = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(
                    $"search/movie?query={Uri.EscapeDataString(cleanTitle)}&include_adult=false&language=en-US"
                );
                match = searchResult?.Results.FirstOrDefault();
            }

            return match is null ? null : await GetMovieDetailsByIdAsync(match.Id);
        }

        public async Task<TmdbMovieResult?> GetMovieDetailsByIdAsync(int tmdbId)
        {
            using var response = await _httpClient.GetAsync(
                $"movie/{tmdbId}?append_to_response=credits,keywords,release_dates&language=en-US"
            );

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var details = await response.Content.ReadFromJsonAsync<TmdbMovieDetailsResponse>();
            if (details is null || details.Adult) return null;

            var finalTitle = details.Title;
            var finalOverview = string.IsNullOrWhiteSpace(details.Overview) ? null : details.Overview.Trim();
            var finalTagline = string.IsNullOrWhiteSpace(details.Tagline) ? null : details.Tagline.Trim();

            var people = new List<TmdbPersonResult>();

            if (details.Credits?.Cast is not null)
            {
                people.AddRange(details.Credits.Cast.Take(10).Select(c => new TmdbPersonResult(
                    c.Id,
                    c.Name,
                    c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                    ActorRole.Actor
                )));
            }

            if (details.Credits?.Crew is not null)
            {
                var directorsAndProducers = details.Credits.Crew
                    .Where(c => c.Job is "Director" or "Producer")
                    .Take(5)
                    .Select(c => new TmdbPersonResult(
                        c.Id,
                        c.Name,
                        c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                        c.Job == "Director" ? ActorRole.Director : ActorRole.Producer
                    ));
                people.AddRange(directorsAndProducers);
            }

            var writers = details.Credits?.Crew
                .Where(c => c.Job is "Screenplay" or "Writer")
                .Select(c => c.Name)
                .Distinct()
                .ToList();
            var screenplay = writers is { Count: > 0 } ? string.Join(", ", writers) : null;

            DateOnly? releaseDate = DateOnly.TryParse(details.ReleaseDate, out var parsedDate)
                ? parsedDate
                : null;

            return new TmdbMovieResult(
                TmdbId: details.Id,
                Title: finalTitle,
                OriginalTitle: details.OriginalTitle,
                Tagline: finalTagline,
                Overview: finalOverview,
                DurationInSeconds: details.Runtime is > 0 ? details.Runtime.Value * 60 : null,
                ReleaseDate: releaseDate,
                PosterUrl: details.PosterPath is not null ? $"{PosterBaseUrl}{details.PosterPath}" : null,
                BackdropUrl: details.BackdropPath is not null ? $"{BackdropBaseUrl}{details.BackdropPath}" : null,
                Screenplay: screenplay,
                AgeRating: ExtractAgeRating(details.ReleaseDates),
                Countries: details.ProductionCountries.Select(c => c.Name).ToList(),
                Genres: details.Genres.Select(MapGenre).ToList(),
                Tags: details.Keywords?.Keywords.Select(k => k.Name).Take(10).ToList() ?? [],
                People: people
            );
        }

        public async Task<TmdbTvResult?> FindTvDetailsAsync(
            string title,
            int? year = null,
            bool preferClassic = false,
            CancellationToken ct = default)
        {
            var (cleanTitle, extractedYear) = CleanSeriesTitleAndYear(title, year);
            if (string.IsNullOrWhiteSpace(cleanTitle)) return null;

            var searchUrl = $"search/tv?query={Uri.EscapeDataString(cleanTitle)}&include_adult=false&language=en-US";
            if (extractedYear.HasValue)
                searchUrl += $"&first_air_date_year={extractedYear.Value}";

            var searchResult = await _httpClient.GetFromJsonAsync<TmdbTvSearchResponse>(searchUrl, ct);
            var match = PickBestTvSearchMatch(searchResult?.Results, extractedYear, preferClassic);

            if (match is null && extractedYear.HasValue)
            {
                searchResult = await _httpClient.GetFromJsonAsync<TmdbTvSearchResponse>(
                    $"search/tv?query={Uri.EscapeDataString(cleanTitle)}&include_adult=false&language=en-US",
                    ct
                );
                match = PickBestTvSearchMatch(searchResult?.Results, null, preferClassic);
            }

            return match is null ? null : await GetTvDetailsByIdAsync(match.Id, ct);
        }

        private static TmdbTvSearchItem? PickBestTvSearchMatch(
            List<TmdbTvSearchItem>? results,
            int? expectedYear,
            bool preferClassic)
        {
            if (results is null || results.Count == 0)
                return null;

            if (expectedYear.HasValue)
            {
                var yearMatch = results.FirstOrDefault(r =>
                    ParseTmdbDate(r.FirstAirDate)?.Year is int y && Math.Abs(y - expectedYear.Value) <= 1);
                if (yearMatch is not null)
                    return yearMatch;
            }

            if (preferClassic)
            {
                // Avoid matching recent 2020s remakes (e.g. 2024 Shogun) when importing from classic_tv
                var classicMatch = results.FirstOrDefault(r =>
                    ParseTmdbDate(r.FirstAirDate)?.Year is int y && y <= 2010);
                if (classicMatch is not null)
                    return classicMatch;
            }

            return results.FirstOrDefault();
        }

        public async Task<TmdbTvResult?> GetTvDetailsByIdAsync(int tmdbTvId, CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync(
                $"tv/{tmdbTvId}?append_to_response=credits,keywords,content_ratings&language=en-US",
                ct
            );

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var details = await response.Content.ReadFromJsonAsync<TmdbTvDetailsResponse>(ct);
            if (details is null) return null;

            var people = new List<TmdbPersonResult>();

            if (details.Credits?.Cast is not null)
            {
                people.AddRange(details.Credits.Cast.Take(10).Select(c => new TmdbPersonResult(
                    c.Id,
                    c.Name,
                    c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                    ActorRole.Actor
                )));
            }

            if (details.Credits?.Crew is not null)
            {
                var directorsAndProducers = details.Credits.Crew
                    .Where(c => c.Job is "Director" or "Producer" or "Executive Producer")
                    .Take(5)
                    .Select(c => new TmdbPersonResult(
                        c.Id,
                        c.Name,
                        c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                        c.Job == "Director" ? ActorRole.Director : ActorRole.Producer
                    ));
                people.AddRange(directorsAndProducers);
            }

            var writers = details.CreatedBy
                .Select(c => c.Name)
                .Concat(details.Credits?.Crew
                    .Where(c => c.Job is "Screenplay" or "Writer" or "Story")
                    .Select(c => c.Name) ?? [])
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .ToList();

            var screenplay = writers.Count > 0 ? string.Join(", ", writers) : null;
            var episodeRunMinutes = details.EpisodeRunTime.FirstOrDefault(r => r > 0);
            var seasons = details.Seasons
                .Select(s => new TmdbTvSeasonSummaryResult(
                    s.SeasonNumber,
                    s.Name,
                    string.IsNullOrWhiteSpace(s.Overview) ? null : s.Overview.Trim(),
                    s.EpisodeCount,
                    ParseTmdbDate(s.AirDate)
                ))
                .ToList();

            return new TmdbTvResult(
                TmdbId: details.Id,
                Title: details.Name,
                OriginalTitle: details.OriginalName,
                Tagline: string.IsNullOrWhiteSpace(details.Tagline) ? null : details.Tagline.Trim(),
                Overview: string.IsNullOrWhiteSpace(details.Overview) ? null : details.Overview.Trim(),
                EpisodeDurationInSeconds: episodeRunMinutes > 0 ? episodeRunMinutes * 60 : null,
                FirstAirDate: ParseTmdbDate(details.FirstAirDate),
                PosterUrl: details.PosterPath is not null ? $"{PosterBaseUrl}{details.PosterPath}" : null,
                BackdropUrl: details.BackdropPath is not null ? $"{BackdropBaseUrl}{details.BackdropPath}" : null,
                Screenplay: screenplay,
                AgeRating: ExtractTvAgeRating(details.ContentRatings),
                Countries: details.ProductionCountries.Select(c => c.Name).ToList(),
                Genres: details.Genres.Select(MapGenre).ToList(),
                Tags: details.Keywords?.Results.Select(k => k.Name).Take(10).ToList() ?? [],
                People: people,
                Seasons: seasons
            );
        }

        public async Task<TmdbTvSeasonDetailsResult?> GetTvSeasonDetailsAsync(
            int tmdbTvId,
            int seasonNumber,
            CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync(
                $"tv/{tmdbTvId}/season/{seasonNumber}?language=en-US",
                ct
            );

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var details = await response.Content.ReadFromJsonAsync<TmdbTvSeasonDetailsResponse>(ct);
            if (details is null) return null;

            var episodes = details.Episodes
                .Select(e => new TmdbTvEpisodeResult(
                    EpisodeNumber: e.EpisodeNumber,
                    Name: e.Name,
                    Overview: string.IsNullOrWhiteSpace(e.Overview) ? null : e.Overview.Trim(),
                    DurationInSeconds: e.Runtime is > 0 ? e.Runtime.Value * 60 : null,
                    AirDate: ParseTmdbDate(e.AirDate),
                    ThumbnailUrl: e.StillPath is not null ? $"{StillBaseUrl}{e.StillPath}" : null
                ))
                .ToList();

            return new TmdbTvSeasonDetailsResult(
                SeasonNumber: details.SeasonNumber,
                Name: details.Name,
                Overview: string.IsNullOrWhiteSpace(details.Overview) ? null : details.Overview.Trim(),
                AirDate: ParseTmdbDate(details.AirDate),
                Episodes: episodes
            );
        }

        private static (string CleanTitle, int? Year) CleanSeriesTitleAndYear(string title, int? year)
        {
            var (clean, extractedYear) = CleanTitleAndYear(title, year);
            clean = Regex.Replace(
                clean,
                @"\b(Season\s*\d+|S\d{1,2}|Complete\s+Series|Full\s+Series|TV\s+Series|Mini-?series|Episodes?\s*\d+[-–]\d+|All\s+Episodes)\b.*$",
                string.Empty,
                RegexOptions.IgnoreCase
            );
            clean = Regex.Replace(clean, @"\s+", " ").Trim(' ', '-', ':', ',');
            return (clean, extractedYear);
        }

        private static string? ExtractTvAgeRating(TmdbContentRatingsWrapper? wrapper)
        {
            if (wrapper is null) return null;

            foreach (var iso in new[] { "US", "UA", "GB" })
            {
                var rating = wrapper.Results
                    .FirstOrDefault(r => r.IsoCode.Equals(iso, StringComparison.OrdinalIgnoreCase))?
                    .Rating;

                if (!string.IsNullOrWhiteSpace(rating))
                    return rating.Trim();
            }

            return null;
        }

        public async Task<int?> FindPersonIdByNameAsync(string name, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            var url = $"search/person?query={Uri.EscapeDataString(name.Trim())}&language=en-US";
            var searchResult = await _httpClient.GetFromJsonAsync<TmdbPersonSearchResponse>(url, ct);
            var exactMatch = searchResult?.Results.FirstOrDefault(r =>
                r.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

            return exactMatch?.Id ?? searchResult?.Results.FirstOrDefault()?.Id;
        }

        public async Task<TmdbPersonDetailsResult?> GetPersonDetailsByIdAsync(int tmdbId, CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync(
                $"person/{tmdbId}?append_to_response=external_ids,combined_credits&language=en-US",
                ct
            );

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var details = await response.Content.ReadFromJsonAsync<TmdbPersonDetailsResponse>(ct);
            if (details is null) return null;

            var bio = string.IsNullOrWhiteSpace(details.Biography) ? null : details.Biography.Trim();
            var wikidataId = !string.IsNullOrWhiteSpace(details.ExternalIds?.WikidataId)
                && Regex.IsMatch(details.ExternalIds.WikidataId.Trim(), @"^Q\d+$")
                ? details.ExternalIds.WikidataId.Trim()
                : null;

            return new TmdbPersonDetailsResult(
                TmdbId: details.Id,
                Name: details.Name,
                Biography: bio,
                BirthDate: ParseTmdbDate(details.Birthday),
                DeathDate: ParseTmdbDate(details.Deathday),
                PlaceOfBirth: string.IsNullOrWhiteSpace(details.PlaceOfBirth) ? null : details.PlaceOfBirth.Trim(),
                CountryOfBirth: ExtractCountryFromPlaceOfBirth(details.PlaceOfBirth),
                ProfileUrl: details.ProfilePath is not null ? $"{PosterBaseUrl}{details.ProfilePath}" : null,
                WikidataId: wikidataId,
                EarliestCreditDate: ExtractEarliestCreditDate(details.CombinedCredits)
            );
        }

        private static DateOnly? ParseTmdbDate(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (!DateOnly.TryParse(raw, out var parsed)) return null;
            return parsed.Year is >= 1800 and <= 2100 ? parsed : null;
        }

        private static DateOnly? ExtractEarliestCreditDate(TmdbCombinedCreditsDto? credits)
        {
            if (credits is null) return null;

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            static bool IsSelfAppearance(TmdbCreditEntryDto c) =>
                !string.IsNullOrWhiteSpace(c.Character) &&
                (c.Character.Equals("Self", StringComparison.OrdinalIgnoreCase) ||
                 c.Character.StartsWith("Self ", StringComparison.OrdinalIgnoreCase) ||
                 c.Character.StartsWith("Self-", StringComparison.OrdinalIgnoreCase) ||
                 c.Character.Contains("(archive footage)", StringComparison.OrdinalIgnoreCase));

            IEnumerable<DateOnly> ExtractDates(IEnumerable<TmdbCreditEntryDto> entries)
            {
                foreach (var entry in entries)
                {
                    var date = ParseTmdbDate(entry.ReleaseDate) ?? ParseTmdbDate(entry.FirstAirDate);
                    if (date.HasValue && date.Value.Year >= 1888 && date.Value <= today)
                        yield return date.Value;
                }
            }

            var nonSelfCast = credits.Cast.Where(c => !IsSelfAppearance(c));
            var preferredDates = ExtractDates(nonSelfCast).Concat(ExtractDates(credits.Crew)).ToList();
            if (preferredDates.Count > 0)
                return preferredDates.Min();

            var allDates = ExtractDates(credits.Cast).ToList();
            return allDates.Count > 0 ? allDates.Min() : null;
        }

        private static string? ExtractCountryFromPlaceOfBirth(string? placeOfBirth)
        {
            if (string.IsNullOrWhiteSpace(placeOfBirth)) return null;

            var lastSegment = placeOfBirth
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .LastOrDefault();

            if (string.IsNullOrWhiteSpace(lastSegment)) return null;

            //remove optional trailing parenthetical notes, e.g. "USA [now ...]" or "England, UK"
            var cleaned = Regex.Replace(lastSegment, @"\s*[\[\(].*?[\]\)]", "").Trim(' ', '.', ';');
            if (string.IsNullOrWhiteSpace(cleaned)) return null;

            return cleaned.ToUpperInvariant() switch
            {
                "USA" or "U.S." or "U.S.A." or "US" or "UNITED STATES OF AMERICA" => "United States",
                "UK" or "U.K." or "ENGLAND" or "SCOTLAND" or "WALES" or "NORTHERN IRELAND" or "GREAT BRITAIN" => "United Kingdom",
                "USSR" or "SOVIET UNION" => "Soviet Union",
                _ => cleaned
            };
        }

        private static (string CleanTitle, int? Year) CleanTitleAndYear(string title, int? year)
        {
            var clean = WebUtility.HtmlDecode(title).Trim();

            // Handle glued CamelCase Archive.org titles/IDs (e.g. "TheFastandtheFuriousJohnIreland1954goofyrip")
            if (!clean.Contains(' ') && Regex.IsMatch(clean, @"[a-z][A-Z]"))
            {
                clean = Regex.Replace(clean, @"([a-z])([A-Z])", "$1 $2");
                clean = Regex.Replace(clean, @"([A-Za-z])((?:18|19|20)\d{2})", "$1 $2");
                clean = Regex.Replace(clean, @"((?:18|19|20)\d{2})([A-Za-z])", "$1 $2");
            }

            var startYearMatch = Regex.Match(clean, @"^\s*((?:18|19|20)\d{2})\s*(?:[-–—:]|\s)\s*(.+)$");
            if (startYearMatch.Success)
            {
                if (!year.HasValue && int.TryParse(startYearMatch.Groups[1].Value, out var parsedStartYear))
                    year = parsedStartYear;

                clean = startYearMatch.Groups[2].Value.Trim();
            }
            else
            {
                if (!year.HasValue)
                {
                    var anyYearMatch = Regex.Match(clean, @"(?<!\d)((?:18|19|20)\d{2})(?!\d)");
                    if (anyYearMatch.Success && int.TryParse(anyYearMatch.Groups[1].Value, out var parsedYear))
                        year = parsedYear;
                }

                clean = Regex.Replace(clean, @"\(\s*(?:18|19|20)\d{2}\s*\).*$", "");
                clean = Regex.Replace(clean, @"(?<=\S\s)\b(?:18|19|20)\d{2}\b.*$", "");
            }

            clean = Regex.Replace(clean, @"\[.*?\]", " ");
            clean = Regex.Replace(clean, @"\(.*?\)", " ");

            if (clean.Contains(" - "))
            {
                var firstPart = clean.Split(" - ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(firstPart))
                    clean = firstPart;
            }

            clean = Regex.Replace(clean, @"-(HD|Trailer|VOSE|VO|VE)\b.*$", "", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @",?\s*(Turkish|Iranian|Full|Complete)\s+Movie.*$", "", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"_+", " ");
            clean = Regex.Replace(clean, @"[""«»]", "");
            clean = Regex.Replace(clean, @"\s+", " ").Trim(' ', '-', ':', ',');

            return (clean, year);
        }

        private static string? ExtractAgeRating(TmdbReleaseDatesWrapper? wrapper)
        {
            if (wrapper is null) return null;

            foreach (var iso in new[] { "US", "UA", "GB" })
            {
                var cert = wrapper.Results
                    .FirstOrDefault(r => r.IsoCode == iso)?
                    .ReleaseDates
                    .Select(d => d.Certification)
                    .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));

                if (cert is not null) return cert;
            }

            return null;
        }
    }
}
