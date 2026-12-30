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

    public record TmdbMovieMatchOptions(
        int? ExpectedYear = null,
        int? VideoDurationSeconds = null,
        bool RequireAnimationGenre = false,
        bool PreferAnimationGenre = false,
        bool EnforceDurationCheck = true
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
        private const int AnimationGenreId = 16;
        private const int MaxCandidateDetailsToInspect = 4;

        private static readonly HashSet<string> GenericFranchiseOrStudioNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "noveltoon", "noveltoons", "looney tunes", "looney tune", "merrie melodies",
            "terrytoons", "terrytoon", "silly symphonies", "silly symphony", "color classics",
            "color classic", "tom and jerry", "tom & jerry", "popeye", "popeye the sailor",
            "bugs bunny", "porky pig", "daffy duck", "mickey mouse", "donald duck", "goofy",
            "woody woodpecker", "betty boop", "casper", "mighty mouse", "heckle and jeckle",
            "heckle & jeckle", "little lulu", "little audrey", "herman and katnip", "baby huey",
            "felix the cat", "droopy", "pink panther", "flintstones", "scooby doo",
            "paramount", "paramount pictures", "fleischer", "fleischer studios", "famous studios",
            "warner bros", "warner brothers", "wb kids", "walt disney", "disney", "mgm",
            "mgm cartoon", "mgm cartoons", "columbia", "columbia pictures", "screen gems",
            "harveytoons", "harvey cartoons", "united artists", "universal", "rko",
            "classic cartoon", "classic cartoons", "vintage cartoon", "vintage cartoons",
            "old cartoon", "old cartoons", "retro cartoon", "retro cartoons", "cartoons",
            "cartoon", "animation", "animated", "short film", "short films",
            "public domain", "public domain movie", "public domain movies",
            "full movie", "full movies", "free movie", "free movies",
            "classic movie", "classic movies", "classic cinema", "classic film", "classic films",
            "silent film", "silent movie", "film noir", "horror", "horror movie", "comedy",
            "drama", "thriller", "western", "sci fi", "science fiction", "documentary"
        };

        private static readonly Regex TitleSeparatorRegex = new(
            @"(?:\s*(?:\||//)\s*|\s+[-–—]\s+)",
            RegexOptions.Compiled
        );

        private static readonly Regex PureNoiseSegmentRegex = new(
            @"^(?:tv\s*print|16\s*mm(?:\s*print)?|35\s*mm(?:\s*print)?|8\s*mm(?:\s*print)?|" +
            @"full\s+(?:hd\s+|free\s+|classic\s+|color\s+|colorized\s+|silent\s+|animated\s+|length\s+)?(?:movie|film|cartoon|episode|video)|" +
            @"free\s+(?:full\s+)?(?:movie|film|cartoon|classic|cinema)|" +
            @"official\s+(?:teaser\s+|hd\s+|4k\s+)?trailer(?:\s*#?\d+)?|teaser\s+trailer|" +
            @"classic\s+(?:cartoon|cartoons|movie|movies|cinema|film|films|horror|comedy|noir|western|sci-?fi)(?:\s+compilation)?|" +
            @"vintage\s+(?:cartoon|cartoons|animation|film|movie)|" +
            @"public\s+domain(?:\s+(?:movie|film|cartoon|classic)s?)?|" +
            @"english\s+subtitles?|eng\s+sub(?:s)?|with\s+subtitles?|closed\s+captions?|cc|" +
            @"(?:hd|uhd|4k|2k|1080p|720p|480p|remastered|restored|colorized|uncut|unrated|widescreen|hq|vhs|dvd\s*rip|tv\s*rip|raw\s+scan)(?:\s+(?:hd|uhd|4k|1080p|720p|remastered|restored|colorized|version|print))*|" +
            @"part\s*\d+|ep(?:isode)?\.?\s*\d+|vol(?:ume)?\.?\s*\d+|#\d+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );

        private static readonly Regex TrailingNoiseRegex = new(
            @"\b(?:full\s+(?:hd\s+|free\s+|classic\s+|horror\s+|action\s+|comedy\s+|sci-?fi\s+|drama\s+|animated\s+|length\s+)?(?:movie|film|cartoon)|" +
            @"free\s+(?:full\s+)?(?:movie|film|cartoon)|" +
            @"official\s+(?:teaser\s+|hd\s+|4k\s+)?trailer|teaser\s+trailer|trailer\s*#?\d*|" +
            @"public\s+domain|colorized|restored|remastered|tv\s+print|16\s*mm\s+print|35\s*mm\s+print|" +
            @"english\s+subtitles?|eng\s+sub(?:s)?|4k|uhd|1080p|720p|hd)\b.*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled
        );

        private static readonly HashSet<string> LeadingArticles = new(StringComparer.OrdinalIgnoreCase)
        {
            "the", "a", "an"
        };

        private static readonly HashSet<string> ConnectorStopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "the", "a", "an", "and", "of", "in", "on", "at", "to", "for", "with"
        };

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

        public Task<TmdbMovieResult?> FindMovieDetailsAsync(
            string title,
            int? year = null,
            TmdbMovieMatchOptions? options = null,
            CancellationToken ct = default)
        {
            var (candidates, extractedYear) = ExtractPrioritizedMovieTitleCandidates(title, year ?? options?.ExpectedYear);
            if (candidates.Count == 0)
                return Task.FromResult<TmdbMovieResult?>(null);

            var effectiveOptions = (options ?? new TmdbMovieMatchOptions()) with
            {
                ExpectedYear = extractedYear
            };

            return FindMovieDetailsByCandidatesAsync(candidates, effectiveOptions, ct);
        }

        public async Task<TmdbMovieResult?> FindMovieDetailsByCandidatesAsync(
            IReadOnlyList<string> titleCandidates,
            TmdbMovieMatchOptions? options = null,
            CancellationToken ct = default)
        {
            if (titleCandidates is null || titleCandidates.Count == 0)
                return null;

            var matchOptions = options ?? new TmdbMovieMatchOptions();
            var triedQueries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var rawCandidate in titleCandidates)
            {
                var (cleanCandidate, candidateYear) = CleanTitleSegment(rawCandidate, matchOptions.ExpectedYear);
                if (string.IsNullOrWhiteSpace(cleanCandidate) || !triedQueries.Add(cleanCandidate))
                    continue;

                var candidateOptions = matchOptions with
                {
                    ExpectedYear = candidateYear ?? matchOptions.ExpectedYear
                };

                var matched = await SearchAndValidateMovieCandidateAsync(cleanCandidate, candidateOptions, ct);
                if (matched is not null)
                    return matched;
            }

            return null;
        }

        public static (List<string> Candidates, int? ExtractedYear) ExtractPrioritizedMovieTitleCandidates(
            string rawTitle,
            int? fallbackYear = null)
        {
            if (string.IsNullOrWhiteSpace(rawTitle))
                return ([], fallbackYear);

            var decoded = SplitGluedCamelCase(WebUtility.HtmlDecode(rawTitle).Trim());

            int? extractedYear = fallbackYear;
            if (!extractedYear.HasValue)
            {
                var yearMatch = Regex.Match(decoded, @"(?<!\d)((?:18|19|20)\d{2})(?!\d)");
                if (yearMatch.Success && int.TryParse(yearMatch.Groups[1].Value, out var parsed) && parsed is >= 1888 and <= 2030)
                    extractedYear = parsed;
            }

            var rawSegments = TitleSeparatorRegex.Split(decoded)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            var specificSegments = new List<string>();
            var genericSegments = new List<string>();

            foreach (var rawSegment in rawSegments)
            {
                var (cleaned, segYear) = CleanTitleSegment(rawSegment, extractedYear);
                if (!extractedYear.HasValue && segYear.HasValue)
                    extractedYear = segYear;

                if (string.IsNullOrWhiteSpace(cleaned) || cleaned.Length < 2)
                    continue;

                if (PureNoiseSegmentRegex.IsMatch(cleaned))
                    continue;

                if (IsGenericFranchiseOrStudio(cleaned))
                {
                    if (!genericSegments.Contains(cleaned, StringComparer.OrdinalIgnoreCase))
                        genericSegments.Add(cleaned);
                }
                else
                {
                    if (!specificSegments.Contains(cleaned, StringComparer.OrdinalIgnoreCase))
                        specificSegments.Add(cleaned);
                }
            }

            var prioritized = new List<string>();

            if (specificSegments.Count == 1)
            {
                prioritized.Add(specificSegments[0]);
            }
            else if (specificSegments.Count >= 2)
            {
                //try combined first, then individual segments
                var combined = $"{specificSegments[0]}: {specificSegments[1]}";
                prioritized.Add(combined);
                prioritized.AddRange(specificSegments);
            }
            else if (genericSegments.Count == 1)
            {
                //single-segment titles that share a franchise name
                prioritized.Add(genericSegments[0]);
            }

            return (prioritized, extractedYear);
        }

        private async Task<TmdbMovieResult?> SearchAndValidateMovieCandidateAsync(
            string cleanTitle,
            TmdbMovieMatchOptions options,
            CancellationToken ct)
        {
            //search with explicit year if available
            if (options.ExpectedYear.HasValue)
            {
                var yearUrl = $"search/movie?query={Uri.EscapeDataString(cleanTitle)}&include_adult=false&language=en-US&year={options.ExpectedYear.Value}";
                var yearSearch = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(yearUrl, ct);
                var yearMatch = await PickValidatedMovieFromSearchAsync(cleanTitle, yearSearch?.Results, options, ct);
                if (yearMatch is not null)
                    return yearMatch;
            }

            //broader search without year query param (still scored against ExpectedYear if present)
            var broadUrl = $"search/movie?query={Uri.EscapeDataString(cleanTitle)}&include_adult=false&language=en-US";
            var broadSearch = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(broadUrl, ct);
            return await PickValidatedMovieFromSearchAsync(cleanTitle, broadSearch?.Results, options, ct);
        }

        private async Task<TmdbMovieResult?> PickValidatedMovieFromSearchAsync(
            string queryTitle,
            List<TmdbSearchItem>? results,
            TmdbMovieMatchOptions options,
            CancellationToken ct)
        {
            if (results is null || results.Count == 0)
                return null;

            var scoredCandidates = results
                .Where(r => !r.Adult)
                .Where(r => !options.RequireAnimationGenre || r.GenreIds.Contains(AnimationGenreId))
                .Select(r => new { Item = r, Score = ScoreMovieSearchItem(queryTitle, r, options) })
                .Where(x => x.Score.HasValue)
                .OrderByDescending(x => x.Score!.Value)
                .Take(MaxCandidateDetailsToInspect)
                .ToList();

            foreach (var candidate in scoredCandidates)
            {
                var details = await GetMovieDetailsByIdAsync(candidate.Item.Id, ct);
                if (details is null)
                    continue;

                if (options.RequireAnimationGenre && !details.Genres.Any(g => g.Slug == "animation"))
                    continue;

                if (options.EnforceDurationCheck &&
                    options.VideoDurationSeconds is > 0 &&
                    !IsDurationCompatible(options.VideoDurationSeconds.Value, details.DurationInSeconds))
                {
                    continue;
                }

                return details;
            }

            return null;
        }

        private static double? ScoreMovieSearchItem(
            string queryTitle,
            TmdbSearchItem item,
            TmdbMovieMatchOptions options)
        {
            var titleSimilarity = Math.Max(
                ComputeTitleSimilarity(queryTitle, item.Title),
                ComputeTitleSimilarity(queryTitle, item.OriginalTitle)
            );

            //reject unrelated titles
            if (titleSimilarity < 0.60)
                return null;

            double score = titleSimilarity * 100.0;

            //penalize subtitle-heavy sequels/spin-offs when query had no subtitle
            if (!queryTitle.Contains(':') && item.Title.Contains(':') && titleSimilarity < 0.90)
                score -= 25.0;

            if (options.PreferAnimationGenre && item.GenreIds.Contains(AnimationGenreId))
                score += 25.0;

            if (options.ExpectedYear.HasValue)
            {
                var itemYear = ParseTmdbDate(item.ReleaseDate)?.Year;
                if (itemYear.HasValue)
                {
                    var diff = Math.Abs(itemYear.Value - options.ExpectedYear.Value);
                    score += diff switch
                    {
                        0 => 40.0,
                        1 => 25.0,
                        2 => 10.0,
                        <= 5 => 0.0,
                        _ => -35.0
                    };
                }
            }

            //tiny popularity tie-breaker so title/year/genre accuracy always wins over modern remakes
            score += Math.Min(item.Popularity, 20.0) * 0.15;

            return score >= 50.0 ? score : null;
        }

        private static bool IsDurationCompatible(int videoDurationSeconds, int? tmdbDurationSeconds)
        {
            //some classic shorts on TMDB have missing/0 runtime — don't falsely discard a strong title/genre match
            if (videoDurationSeconds <= 0 || tmdbDurationSeconds is not > 0)
                return true;

            double video = videoDurationSeconds;
            double tmdb = tmdbDurationSeconds.Value;

            //hard guard against matching a short cartoon (<= 20m) to a feature film (>= 45m), or vice versa
            if ((video <= 1200 && tmdb >= 2700) || (video >= 2700 && tmdb <= 1200))
                return false;

            var ratio = video / tmdb;

            //short cartoons (<= 15m video & <= 20m TMDB) often include YouTube intros/outros or trimmed credits
            if (video <= 900 && tmdb <= 1200)
                return Math.Abs(video - tmdb) <= 240 || (ratio >= 0.45 && ratio <= 2.2);

            return ratio >= 0.50 && ratio <= 2.0;
        }

        private static double ComputeTitleSimilarity(string? query, string? candidate)
        {
            var normQuery = NormalizeTitleForComparison(query);
            var normCandidate = NormalizeTitleForComparison(candidate);

            if (string.IsNullOrEmpty(normQuery) || string.IsNullOrEmpty(normCandidate))
                return 0.0;

            if (normQuery == normCandidate)
                return 1.0;

            var strippedQuery = StripLeadingArticle(normQuery);
            var strippedCandidate = StripLeadingArticle(normCandidate);
            if (strippedQuery == strippedCandidate && strippedQuery.Length > 0)
                return 0.98;

            var queryTokens = TokenizeComparisonTitle(normQuery);
            var candidateTokens = TokenizeComparisonTitle(normCandidate);
            if (queryTokens.Count == 0 || candidateTokens.Count == 0)
                return 0.0;

            var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
            var dice = (2.0 * overlap) / (queryTokens.Count + candidateTokens.Count);

            //also check without stop words like "the", "of", "and" to avoid false matches on short phrases
            var qContent = queryTokens.Where(t => !ConnectorStopWords.Contains(t)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var cContent = candidateTokens.Where(t => !ConnectorStopWords.Contains(t)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (qContent.Count > 0 && cContent.Count > 0)
            {
                var contentOverlap = qContent.Intersect(cContent, StringComparer.OrdinalIgnoreCase).Count();
                if (contentOverlap == 0)
                    return 0.0;

                var contentDice = (2.0 * contentOverlap) / (qContent.Count + cContent.Count);
                return Math.Min(dice, contentDice);
            }

            return dice;
        }

        private static string NormalizeTitleForComparison(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var cleaned = WebUtility.HtmlDecode(value).ToLowerInvariant();
            cleaned = cleaned.Replace("&", " and ");
            cleaned = cleaned.Replace("'", string.Empty).Replace("’", string.Empty);
            cleaned = Regex.Replace(cleaned, @"[^\p{L}\p{N}]+", " ");
            return Regex.Replace(cleaned, @"\s+", " ").Trim();
        }

        private static string StripLeadingArticle(string normalized)
        {
            var spaceIdx = normalized.IndexOf(' ');
            if (spaceIdx <= 0) return normalized;
            var firstWord = normalized[..spaceIdx];
            return LeadingArticles.Contains(firstWord) ? normalized[(spaceIdx + 1)..].Trim() : normalized;
        }

        private static HashSet<string> TokenizeComparisonTitle(string normalized) =>
            normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        private static bool IsGenericFranchiseOrStudio(string cleanedSegment)
        {
            var normalized = NormalizeTitleForComparison(cleanedSegment);
            if (string.IsNullOrEmpty(normalized))
                return true;

            if (GenericFranchiseOrStudioNames.Contains(normalized))
                return true;

            var withoutArticle = StripLeadingArticle(normalized);
            if (GenericFranchiseOrStudioNames.Contains(withoutArticle))
                return true;

            return Regex.IsMatch(
                normalized,
                @"^(?:a\s+)?(?:paramount|fleischer|famous\s+studios|terrytoons?|noveltoons?|looney\s+tunes|merrie\s+melodies|walt\s+disney|disney|mgm|warner\s+bros)\s+(?:cartoon|cartoons|short|presents|classic|classics)$",
                RegexOptions.IgnoreCase
            );
        }

        private static (string CleanTitle, int? Year) CleanTitleSegment(string segment, int? fallbackYear)
        {
            var (clean, year) = StripYearFromTitle(WebUtility.HtmlDecode(segment).Trim(), fallbackYear);

            clean = Regex.Replace(clean, @"#\S+", " ");
            clean = Regex.Replace(clean, @"\[.*?\]", " ");
            clean = Regex.Replace(clean, @"\(.*?\)", " ");
            clean = TrailingNoiseRegex.Replace(clean, string.Empty);

            return (NormalizeTitleNoise(clean), year);
        }

        public async Task<TmdbMovieResult?> GetMovieDetailsByIdAsync(int tmdbId, CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync(
                $"movie/{tmdbId}?append_to_response=credits,keywords,release_dates&language=en-US",
                ct
            );

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            var details = await response.Content.ReadFromJsonAsync<TmdbMovieDetailsResponse>(ct);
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
                //avoid matching recent 2020s remakes when importing from classic_tv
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

        private static string SplitGluedCamelCase(string value)
        {
            if (value.Contains(' ') || !Regex.IsMatch(value, @"[a-z][A-Z]"))
                return value;

            value = Regex.Replace(value, @"([a-z])([A-Z])", "$1 $2");
            value = Regex.Replace(value, @"([A-Za-z])((?:18|19|20)\d{2})", "$1 $2");
            value = Regex.Replace(value, @"((?:18|19|20)\d{2})([A-Za-z])", "$1 $2");
            return value;
        }

        private static (string CleanTitle, int? Year) StripYearFromTitle(string clean, int? year)
        {
            var startYearMatch = Regex.Match(clean, @"^\s*((?:18|19|20)\d{2})\s*(?:[-–—:]|\s)\s*(.+)$");
            if (startYearMatch.Success)
            {
                if (!year.HasValue && int.TryParse(startYearMatch.Groups[1].Value, out var parsedStartYear))
                    year = parsedStartYear;

                return (startYearMatch.Groups[2].Value.Trim(), year);
            }

            if (!year.HasValue)
            {
                var anyYearMatch = Regex.Match(clean, @"(?<!\d)((?:18|19|20)\d{2})(?!\d)");
                if (anyYearMatch.Success && int.TryParse(anyYearMatch.Groups[1].Value, out var parsedYear))
                    year = parsedYear;
            }

            clean = Regex.Replace(clean, @"\(\s*(?:18|19|20)\d{2}\s*\).*$", "");
            clean = Regex.Replace(clean, @"(?<=\S\s)\b(?:18|19|20)\d{2}\b.*$", "");
            return (clean, year);
        }

        private static string NormalizeTitleNoise(string clean)
        {
            clean = Regex.Replace(clean, @"-(HD|Trailer|VOSE|VO|VE)\b.*$", "", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @",?\s*(Turkish|Iranian|Full|Complete)\s+Movie.*$", "", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"_+", " ");
            clean = Regex.Replace(clean, @"[""«»]", "");
            return Regex.Replace(clean, @"\s+", " ").Trim(' ', '-', '–', '—', ':', ',', '/');
        }

        private static (string CleanTitle, int? Year) CleanTitleAndYear(string title, int? year)
        {
            var decoded = SplitGluedCamelCase(WebUtility.HtmlDecode(title).Trim());
            var (clean, extractedYear) = StripYearFromTitle(decoded, year);

            clean = Regex.Replace(clean, @"\[.*?\]", " ");
            clean = Regex.Replace(clean, @"\(.*?\)", " ");

            if (clean.Contains(" - "))
            {
                var firstPart = clean.Split(" - ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(firstPart))
                    clean = firstPart;
            }

            return (NormalizeTitleNoise(clean), extractedYear);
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
