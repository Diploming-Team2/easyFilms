using System.Text.RegularExpressions;
using backend.Infrastructure;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public record SeriesBatchImportSummary(
        int SeriesProcessed,
        int SeriesAdded,
        int SeriesUpdated,
        int EpisodesAdded,
        int Skipped,
        int Failed
    );

    public record SingleSeriesImportResult(
        bool Success,
        int StatusCode,
        string Message,
        Guid? MediaItemId = null,
        string? Title = null,
        string? MediaType = null,
        bool CreatedNewSeries = false,
        bool TmdbMatched = false,
        int? TmdbTvId = null,
        int SeasonsCreated = 0,
        int EpisodesAdded = 0,
        int EpisodesSkipped = 0
    );

    public class SeriesImportService
    {
        private readonly ArchiveOrgService _archiveService;
        private readonly TmdbService _tmdbService;
        private readonly AppDbContext _context;
        private readonly ILogger<SeriesImportService> _logger;

        public SeriesImportService(
            ArchiveOrgService archiveService,
            TmdbService tmdbService,
            AppDbContext context,
            ILogger<SeriesImportService> logger)
        {
            _archiveService = archiveService;
            _tmdbService = tmdbService;
            _context = context;
            _logger = logger;
        }

        public async Task<SeriesBatchImportSummary> ImportSeriesBatchAsync(
            int count = 10,
            int page = 1,
            string? collection = "classic_tv",
            string? topic = null,
            int minEpisodes = 2,
            bool requireTmdb = true,
            ArchiveSortBy sortBy = ArchiveSortBy.Downloads,
            CancellationToken ct = default)
        {
            var docs = await _archiveService.SearchByCollectionAsync(collection, topic, count, page, sortBy);

            int processed = 0, seriesAdded = 0, seriesUpdated = 0, episodesAdded = 0, skipped = 0, failed = 0;

            foreach (var doc in docs)
            {
                ct.ThrowIfCancellationRequested();
                processed++;

                try
                {
                    var archiveSeries = await _archiveService.GetSeriesDetailsAsync(doc.Identifier, defaultSeasonNumber: 1, ct);
                    if (archiveSeries is null || archiveSeries.Episodes.Count < minEpisodes)
                    {
                        skipped++;
                        continue;
                    }

                    TmdbTvResult? tmdb = null;
                    try
                    {
                        var preferClassic = string.Equals(collection, "classic_tv", StringComparison.OrdinalIgnoreCase);
                        tmdb = await _tmdbService.FindTvDetailsAsync(
                            archiveSeries.Title,
                            archiveSeries.ReleaseYear,
                            preferClassic: preferClassic,
                            ct: ct
                        );
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "TMDB TV lookup failed for {Title}", archiveSeries.Title);
                    }

                    if (requireTmdb && tmdb is null)
                    {
                        skipped++;
                        continue;
                    }

                    var outcome = await UpsertSeriesAsync(
                        archiveSeries,
                        tmdb,
                        mediaTypeOverride: null,
                        isVerified: false,
                        ct
                    );

                    if (outcome.Conflict)
                    {
                        skipped++;
                        continue;
                    }

                    if (outcome.CreatedNewSeries)
                        seriesAdded++;
                    else if (outcome.EpisodesAdded > 0 || outcome.SeasonsCreated > 0)
                        seriesUpdated++;
                    else
                        skipped++;

                    episodesAdded += outcome.EpisodesAdded;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Failed to import series archive item {Identifier}", doc.Identifier);
                    _context.ChangeTracker.Clear();
                    failed++;
                }
            }

            return new SeriesBatchImportSummary(
                SeriesProcessed: processed,
                SeriesAdded: seriesAdded,
                SeriesUpdated: seriesUpdated,
                EpisodesAdded: episodesAdded,
                Skipped: skipped,
                Failed: failed
            );
        }

        public async Task<SingleSeriesImportResult> ImportSingleSeriesAsync(
            string archiveIdentifier,
            int? tmdbTvId = null,
            int defaultSeasonNumber = 1,
            string? mediaTypeOverride = null,
            bool markAsVerified = true,
            CancellationToken ct = default)
        {
            var cleanId = NormalizeArchiveIdentifier(archiveIdentifier);
            if (string.IsNullOrWhiteSpace(cleanId))
                return new SingleSeriesImportResult(false, 400, "Empty archiveIdentifier.");

            if (defaultSeasonNumber < 0)
                return new SingleSeriesImportResult(false, 400, "defaultSeasonNumber must be 0 or greater.");

            MediaItem.MediaType? parsedTypeOverride = null;
            if (!string.IsNullOrWhiteSpace(mediaTypeOverride))
            {
                if (!Enum.TryParse<MediaItem.MediaType>(mediaTypeOverride.Trim(), ignoreCase: true, out var parsedType))
                    return new SingleSeriesImportResult(false, 400, $"Invalid mediaTypeOverride '{mediaTypeOverride}'.");

                var allowsSeasons = parsedType is MediaItem.MediaType.Series
                    or MediaItem.MediaType.Cartoon
                    or MediaItem.MediaType.Anime;

                if (!allowsSeasons)
                    return new SingleSeriesImportResult(
                        false,
                        400,
                        "mediaTypeOverride for series import must be 'Series', 'Cartoon', or 'Anime'."
                    );

                parsedTypeOverride = parsedType;
            }

            var archiveSeries = await _archiveService.GetSeriesDetailsAsync(cleanId, defaultSeasonNumber, ct);
            if (archiveSeries is null || archiveSeries.Episodes.Count == 0)
            {
                return new SingleSeriesImportResult(
                    false,
                    404,
                    $"'{cleanId}' was not found on archive.org, or it does not contain any .mp4 episode files."
                );
            }

            TmdbTvResult? tmdb;
            if (tmdbTvId is > 0)
            {
                tmdb = await _tmdbService.GetTvDetailsByIdAsync(tmdbTvId.Value, ct);
                if (tmdb is null)
                    return new SingleSeriesImportResult(false, 404, $"TV series with TMDB ID {tmdbTvId.Value} not found.");
            }
            else
            {
                tmdb = await _tmdbService.FindTvDetailsAsync(archiveSeries.Title, archiveSeries.ReleaseYear, ct: ct);
            }

            var isVerified = markAsVerified && tmdb is not null;
            var outcome = await UpsertSeriesAsync(archiveSeries, tmdb, parsedTypeOverride, isVerified, ct);

            if (outcome.Conflict)
            {
                return new SingleSeriesImportResult(
                    false,
                    409,
                    $"Existing media item '{outcome.MediaItem.Title}' already has a direct video URL and cannot accept seasons."
                );
            }

            var statusCode = outcome.CreatedNewSeries ? StatusCodes.Status201Created : StatusCodes.Status200OK;
            var actionText = outcome.CreatedNewSeries ? "imported" : "updated";

            return new SingleSeriesImportResult(
                Success: true,
                StatusCode: statusCode,
                Message: $"Series '{outcome.MediaItem.Title}' has been {actionText} ({outcome.SeasonsCreated} season(s) created, {outcome.EpisodesAdded} episode(s) added, {outcome.EpisodesSkipped} skipped).",
                MediaItemId: outcome.MediaItem.Id,
                Title: outcome.MediaItem.Title,
                MediaType: outcome.MediaItem.Type.ToString(),
                CreatedNewSeries: outcome.CreatedNewSeries,
                TmdbMatched: tmdb is not null,
                TmdbTvId: tmdb?.TmdbId,
                SeasonsCreated: outcome.SeasonsCreated,
                EpisodesAdded: outcome.EpisodesAdded,
                EpisodesSkipped: outcome.EpisodesSkipped
            );
        }

        private async Task<UpsertOutcome> UpsertSeriesAsync(
            ArchiveSeriesResult archiveSeries,
            TmdbTvResult? tmdb,
            MediaItem.MediaType? mediaTypeOverride,
            bool isVerified,
            CancellationToken ct)
        {
            var externalId = tmdb is not null
                ? $"tmdb-tv:{tmdb.TmdbId}"
                : $"archive-series:{archiveSeries.Identifier}";

            var mediaItem = await _context.MediaItems
                .Include(m => m.Seasons)
                .ThenInclude(s => s.Episodes)
                .FirstOrDefaultAsync(m => m.ExternalId == externalId, ct);

            var createdNewSeries = false;

            if (mediaItem is not null)
            {
                if (!string.IsNullOrEmpty(mediaItem.HlsPlaylistUrl))
                    return new UpsertOutcome(mediaItem, false, 0, 0, 0, Conflict: true);
            }
            else
            {
                createdNewSeries = true;
                var fullDesc = tmdb?.Overview ?? archiveSeries.Description;
                var shortDesc = tmdb?.Tagline ?? Truncate(fullDesc, 200);

                DateOnly? releaseDate = tmdb?.FirstAirDate
                    ?? (archiveSeries.ReleaseYear is >= 1888 and <= 2100
                        ? new DateOnly(archiveSeries.ReleaseYear.Value, 1, 1)
                        : null);

                mediaItem = new MediaItem
                {
                    Id = Guid.NewGuid(),
                    ExternalId = externalId,
                    IsVerified = isVerified,
                    Type = ResolveSeriesMediaType(tmdb, mediaTypeOverride),
                    Title = tmdb?.Title ?? archiveSeries.Title,
                    OriginalTitle = tmdb?.OriginalTitle ?? archiveSeries.Title,
                    ShortDescription = shortDesc,
                    FullDescription = fullDesc,
                    DurationInSeconds = tmdb?.EpisodeDurationInSeconds
                        ?? archiveSeries.Episodes.FirstOrDefault(e => e.DurationSeconds > 0)?.DurationSeconds
                        ?? 0,
                    ReleaseDate = releaseDate,
                    AddedDate = DateTime.UtcNow,
                    PosterUrl = tmdb?.PosterUrl ?? archiveSeries.FallbackPosterUrl,
                    BackdropUrl = tmdb?.BackdropUrl ?? archiveSeries.FallbackPosterUrl,
                    HlsPlaylistUrl = null,
                    Screenplay = tmdb?.Screenplay,
                    AgeRating = tmdb?.AgeRating,
                    Countries = tmdb?.Countries ?? [],
                    Tags = tmdb?.Tags ?? []
                };

                if (tmdb is not null)
                {
                    foreach (var tmdbGenre in tmdb.Genres)
                    {
                        var genre = await GetOrCreateGenreAsync(tmdbGenre.Name, tmdbGenre.Slug, ct);
                        if (genre is not null && !mediaItem.Genres.Contains(genre))
                            mediaItem.Genres.Add(genre);
                    }

                    foreach (var group in tmdb.People.GroupBy(p => p.TmdbId))
                    {
                        var first = group.First();
                        var roles = group.Select(p => p.Role).Distinct().ToList();

                        var actor = await GetOrCreateActorAsync(first.TmdbId, first.Name, first.ImageUrl, roles, ct);
                        if (!mediaItem.Actors.Contains(actor))
                            mediaItem.Actors.Add(actor);
                    }
                }

                _context.MediaItems.Add(mediaItem);
            }

            var seasonsCreated = 0;
            var episodesAdded = 0;
            var episodesSkipped = 0;

            TmdbTvSeasonDetailsResult? tmdbSpecials = null;
            var tmdbHasSpecials = tmdb?.Seasons.Any(s => s.SeasonNumber == 0) ?? false;

            var episodeGroupsBySeason = archiveSeries.Episodes
                .GroupBy(e => e.SeasonNumber)
                .OrderBy(g => g.Key)
                .ToList();

            var overflowSpecials = new List<ArchiveEpisodeFile>();

            foreach (var seasonGroup in episodeGroupsBySeason)
            {
                var seasonNumber = seasonGroup.Key;
                var rawSeasonEps = seasonGroup.OrderBy(e => e.EpisodeNumber).ToList();

                TmdbTvSeasonDetailsResult? tmdbSeason = null;
                if (tmdb is not null)
                {
                    try
                    {
                        tmdbSeason = await _tmdbService.GetTvSeasonDetailsAsync(tmdb.TmdbId, seasonNumber, ct);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(
                            ex,
                            "TMDB season lookup failed for TV {TmdbTvId} Season {SeasonNumber}",
                            tmdb.TmdbId,
                            seasonNumber
                        );
                    }
                }

                // If Archive.org numbered episodes continuously across seasons (e.g. Season 2 starts at 033),
                // renumber them relative to 1..N within this season so they align with TMDB season episode numbers.
                var normalizedSeasonEps = NormalizeAbsoluteSeasonNumbering(seasonNumber, rawSeasonEps, tmdbSeason);

                // Route DVD bonus/extra episodes beyond TMDB's season episode count into Season 0 (Specials)
                var regularEps = new List<ArchiveEpisodeFile>();
                if (seasonNumber > 0 && tmdbSeason is { Episodes.Count: > 0 })
                {
                    var maxTmdbEp = tmdbSeason.Episodes.Max(e => e.EpisodeNumber);
                    foreach (var ep in normalizedSeasonEps)
                    {
                        if (ep.EpisodeNumber > maxTmdbEp && tmdbHasSpecials)
                            overflowSpecials.Add(ep);
                        else
                            regularEps.Add(ep);
                    }
                }
                else
                {
                    regularEps = normalizedSeasonEps;
                }

                if (regularEps.Count == 0)
                    continue;

                var (created, added, skipped) = UpsertSeasonEpisodes(
                    mediaItem,
                    archiveSeries,
                    tmdb,
                    seasonNumber,
                    tmdbSeason,
                    regularEps
                );
                seasonsCreated += created;
                episodesAdded += added;
                episodesSkipped += skipped;
            }

            // Process any overflow bonus/special episodes into Season 0 (Specials)
            if (overflowSpecials.Count > 0)
            {
                if (tmdb is not null && tmdbHasSpecials)
                {
                    try
                    {
                        tmdbSpecials = await _tmdbService.GetTvSeasonDetailsAsync(tmdb.TmdbId, 0, ct);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "TMDB Season 0 (Specials) lookup failed for TV {TmdbTvId}", tmdb.TmdbId);
                    }
                }

                var renumberedSpecials = overflowSpecials
                    .OrderBy(e => e.EpisodeNumber)
                    .Select((ep, idx) => ep with { SeasonNumber = 0, EpisodeNumber = idx + 1 })
                    .ToList();

                var (created, added, skipped) = UpsertSeasonEpisodes(
                    mediaItem,
                    archiveSeries,
                    tmdb,
                    seasonNumber: 0,
                    tmdbSpecials,
                    renumberedSpecials
                );
                seasonsCreated += created;
                episodesAdded += added;
                episodesSkipped += skipped;
            }

            await _context.SaveChangesAsync(ct);

            return new UpsertOutcome(
                mediaItem,
                createdNewSeries,
                seasonsCreated,
                episodesAdded,
                episodesSkipped,
                Conflict: false
            );
        }

        private (int SeasonsCreated, int EpisodesAdded, int EpisodesSkipped) UpsertSeasonEpisodes(
            MediaItem mediaItem,
            ArchiveSeriesResult archiveSeries,
            TmdbTvResult? tmdb,
            int seasonNumber,
            TmdbTvSeasonDetailsResult? tmdbSeason,
            List<ArchiveEpisodeFile> archiveEpisodes)
        {
            var seasonsCreated = 0;
            var episodesAdded = 0;
            var episodesSkipped = 0;

            var tmdbSeasonSummary = tmdb?.Seasons.FirstOrDefault(s => s.SeasonNumber == seasonNumber);
            var season = mediaItem.Seasons.FirstOrDefault(s => s.SeasonNumber == seasonNumber);

            if (season is null)
            {
                var airDates = tmdbSeason?.Episodes
                    .Where(e => e.AirDate.HasValue)
                    .Select(e => e.AirDate!.Value)
                    .OrderBy(d => d)
                    .ToList();

                var startAirDate = tmdbSeason?.AirDate
                    ?? tmdbSeasonSummary?.AirDate
                    ?? (airDates is { Count: > 0 } ? airDates[0] : (DateOnly?)null);
                var endAirDate = airDates is { Count: > 0 } ? airDates[^1] : (DateOnly?)null;

                var defaultTitle = seasonNumber == 0 ? "Specials" : $"Season {seasonNumber}";
                season = new Season
                {
                    Id = Guid.NewGuid(),
                    MediaItemId = mediaItem.Id,
                    SeasonNumber = seasonNumber,
                    Title = !string.IsNullOrWhiteSpace(tmdbSeason?.Name)
                        ? tmdbSeason.Name.Trim()
                        : !string.IsNullOrWhiteSpace(tmdbSeasonSummary?.Name)
                            ? tmdbSeasonSummary.Name.Trim()
                            : defaultTitle,
                    Description = tmdbSeason?.Overview ?? tmdbSeasonSummary?.Overview,
                    ReleaseDate = ToUtcDateTime(startAirDate),
                    FinishedDate = ToUtcDateTime(endAirDate)
                };

                mediaItem.Seasons.Add(season);
                _context.Seasons.Add(season);
                seasonsCreated++;
            }

            var tmdbEpisodes = tmdbSeason?.Episodes ?? [];
            var tmdbEpisodesByNumber = tmdbEpisodes
                .GroupBy(e => e.EpisodeNumber)
                .ToDictionary(g => g.Key, g => g.First());

            var usedTmdbEpNumbers = new HashSet<int>();
            var existingEpNumbers = season.Episodes
                .Select(e => e.EpisodeNumber)
                .ToHashSet();

            // Pass 1: match by high-confidence episode title similarity first (handles off-by-1 / DVD vs air order)
            var matchedAssignments = new Dictionary<ArchiveEpisodeFile, TmdbTvEpisodeResult>();
            if (tmdbEpisodes.Count > 0)
            {
                foreach (var archiveEp in archiveEpisodes)
                {
                    var titleMatch = FindBestTmdbEpisodeByTitle(archiveEp.Title, tmdbEpisodes, usedTmdbEpNumbers);
                    if (titleMatch is not null)
                    {
                        matchedAssignments[archiveEp] = titleMatch;
                        usedTmdbEpNumbers.Add(titleMatch.EpisodeNumber);
                    }
                }
            }

            foreach (var archiveEp in archiveEpisodes)
            {
                matchedAssignments.TryGetValue(archiveEp, out var tmdbEp);

                if (tmdbEp is null &&
                    tmdbEpisodesByNumber.TryGetValue(archiveEp.EpisodeNumber, out var byNumber) &&
                    usedTmdbEpNumbers.Add(byNumber.EpisodeNumber))
                {
                    tmdbEp = byNumber;
                }

                var finalEpisodeNumber = tmdbEp?.EpisodeNumber ?? archiveEp.EpisodeNumber;
                if (!existingEpNumbers.Add(finalEpisodeNumber))
                {
                    // Avoid silently dropping a distinct episode when TMDB numbering collided with an existing slot
                    if (existingEpNumbers.Contains(archiveEp.EpisodeNumber))
                    {
                        episodesSkipped++;
                        continue;
                    }
                    finalEpisodeNumber = archiveEp.EpisodeNumber;
                    existingEpNumbers.Add(finalEpisodeNumber);
                }

                var episode = new Episode
                {
                    Id = Guid.NewGuid(),
                    SeasonId = season.Id,
                    EpisodeNumber = finalEpisodeNumber,
                    Title = !string.IsNullOrWhiteSpace(tmdbEp?.Name)
                        ? tmdbEp.Name.Trim()
                        : archiveEp.Title,
                    Description = tmdbEp?.Overview,
                    DurationInSeconds = tmdbEp?.DurationInSeconds
                        ?? archiveEp.DurationSeconds
                        ?? tmdb?.EpisodeDurationInSeconds
                        ?? 0,
                    ThumbnailUrl = tmdbEp?.ThumbnailUrl
                        ?? tmdb?.BackdropUrl
                        ?? tmdb?.PosterUrl
                        ?? archiveSeries.FallbackPosterUrl,
                    HlsPlaylistUrl = archiveEp.VideoUrl
                };

                season.Episodes.Add(episode);
                _context.Episodes.Add(episode);
                episodesAdded++;
            }

            // Always reflect the actual number of playable episodes stored in DB
            season.EpisodeCount = season.Episodes.Count;

            return (seasonsCreated, episodesAdded, episodesSkipped);
        }

        private static List<ArchiveEpisodeFile> NormalizeAbsoluteSeasonNumbering(
            int seasonNumber,
            List<ArchiveEpisodeFile> episodes,
            TmdbTvSeasonDetailsResult? tmdbSeason)
        {
            if (seasonNumber <= 1 || episodes.Count == 0)
                return episodes;

            var minEp = episodes.Min(e => e.EpisodeNumber);
            var tmdbMax = tmdbSeason?.Episodes.Count > 0
                ? tmdbSeason.Episodes.Max(e => e.EpisodeNumber)
                : 0;

            var looksLikeAbsoluteNumbering =
                (tmdbMax > 0 && minEp > tmdbMax) ||
                (minEp > 10 && !episodes.Any(e => e.EpisodeNumber <= 3));

            if (!looksLikeAbsoluteNumbering)
                return episodes;

            return episodes
                .OrderBy(e => e.EpisodeNumber)
                .Select((ep, idx) => ep with { EpisodeNumber = idx + 1 })
                .ToList();
        }

        private static TmdbTvEpisodeResult? FindBestTmdbEpisodeByTitle(
            string archiveTitle,
            List<TmdbTvEpisodeResult> tmdbEpisodes,
            HashSet<int> usedNumbers)
        {
            var archiveTokens = TokenizeTitle(archiveTitle);
            if (archiveTokens.Count < 2)
                return null;

            TmdbTvEpisodeResult? best = null;
            double bestScore = 0;

            foreach (var candidate in tmdbEpisodes)
            {
                if (usedNumbers.Contains(candidate.EpisodeNumber))
                    continue;

                var candidateTokens = TokenizeTitle(candidate.Name);
                if (candidateTokens.Count == 0)
                    continue;

                var overlap = archiveTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
                var score = (2.0 * overlap) / (archiveTokens.Count + candidateTokens.Count);

                if (score >= 0.70 && score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private static HashSet<string> TokenizeTitle(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return [];
            return Regex.Matches(text.ToLowerInvariant(), @"[a-z0-9]+")
                .Select(m => m.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static MediaItem.MediaType ResolveSeriesMediaType(
            TmdbTvResult? tmdb,
            MediaItem.MediaType? mediaTypeOverride)
        {
            if (mediaTypeOverride.HasValue)
                return mediaTypeOverride.Value;

            var isAnimation = tmdb?.Genres.Any(g => g.Slug == "animation") ?? false;
            if (isAnimation)
            {
                var isJapan = tmdb!.Countries.Any(c =>
                    c.Equals("Japan", StringComparison.OrdinalIgnoreCase));
                var hasAnimeTag = tmdb.Tags.Any(t =>
                    t.Equals("anime", StringComparison.OrdinalIgnoreCase));

                return (isJapan || hasAnimeTag)
                    ? MediaItem.MediaType.Anime
                    : MediaItem.MediaType.Cartoon;
            }

            return MediaItem.MediaType.Series;
        }

        private async Task<Genre?> GetOrCreateGenreAsync(string rawName, string rawSlug, CancellationToken ct)
        {
            var name = rawName.Trim();
            var slug = rawSlug.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(slug)) return null;

            var existing = await _context.Genres
                .FirstOrDefaultAsync(g => g.Slug == slug || g.Name.ToLower() == name.ToLower(), ct);

            if (existing is not null) return existing;

            var genre = new Genre
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = slug
            };

            _context.Genres.Add(genre);
            return genre;
        }

        private async Task<Actor> GetOrCreateActorAsync(
            int tmdbId,
            string rawName,
            string? imageUrl,
            List<ActorRole> roles,
            CancellationToken ct)
        {
            var externalId = $"tmdb:{tmdbId}";
            var safeName = Truncate(rawName, 300);

            var existing = await _context.Actors
                .FirstOrDefaultAsync(a => a.ExternalId == externalId, ct);

            if (existing is not null)
            {
                foreach (var role in roles)
                {
                    if (!existing.Roles.Contains(role))
                        existing.Roles.Add(role);
                }

                return existing;
            }

            var actor = new Actor
            {
                Id = Guid.NewGuid(),
                ExternalId = externalId,
                Name = safeName,
                ActorImageUrl = imageUrl,
                Roles = roles
            };

            _context.Actors.Add(actor);
            return actor;
        }

        private static DateTime? ToUtcDateTime(DateOnly? date) =>
            date.HasValue
                ? new DateTime(date.Value.Year, date.Value.Month, date.Value.Day, 0, 0, 0, DateTimeKind.Utc)
                : null;

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var clean = value.Trim();
            return clean.Length <= maxLength ? clean : clean[..(maxLength - 3)] + "...";
        }

        private static string NormalizeArchiveIdentifier(string input)
        {
            var trimmed = input.Trim().TrimEnd('/');
            var marker = "/details/";
            var idx = trimmed.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            return idx >= 0 ? trimmed[(idx + marker.Length)..].Split('/')[0] : trimmed;
        }

        private sealed record UpsertOutcome(
            MediaItem MediaItem,
            bool CreatedNewSeries,
            int SeasonsCreated,
            int EpisodesAdded,
            int EpisodesSkipped,
            bool Conflict
        );
    }
}

