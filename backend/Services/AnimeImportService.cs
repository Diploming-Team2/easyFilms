using System.Text.RegularExpressions;
using backend.Infrastructure;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public record SingleAnimeImportResult(
        bool Success,
        int StatusCode,
        string Message,
        Guid? MediaItemId = null,
        string? Title = null,
        bool AniListMatched = false,
        int? AniListId = null,
        bool IsEpisodic = false,
        int EpisodesAdded = 0
    );

    public class AnimeImportService
    {
        private const int ShortBioMaxLength = 300;
        private static readonly Regex SentenceEndRegex = new(
            @"(?<!\b(?:Mr|Mrs|Ms|Dr|Jr|Sr|St|Prof|Rev|Capt|Col|Gen|Lt|Sgt|vs|etc|No|U\.S|U\.K|[A-Z]))[.!?](?=\s|$)",
            RegexOptions.Compiled
        );

        private readonly ArchiveOrgService _archiveService;
        private readonly AniListService _aniListService;
        private readonly AppDbContext _context;
        private readonly ILogger<AnimeImportService> _logger;

        public AnimeImportService(
            ArchiveOrgService archiveService,
            AniListService aniListService,
            AppDbContext context,
            ILogger<AnimeImportService> logger)
        {
            _archiveService = archiveService;
            _aniListService = aniListService;
            _context = context;
            _logger = logger;
        }

        public async Task<ImportSummary> ImportAnimeBatchAsync(
            int count = 15,
            int page = 1,
            string? collection = null,
            string? topic = "anime",
            bool requireAniList = true,
            ArchiveSortBy sortBy = ArchiveSortBy.Downloads,
            CancellationToken ct = default)
        {
            var docs = await _archiveService.SearchByCollectionAsync(collection, topic, count, page, sortBy);
            int added = 0, skipped = 0, failed = 0;

            foreach (var doc in docs)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    var archiveSeries = await _archiveService.GetSeriesDetailsAsync(doc.Identifier, defaultSeasonNumber: 1, ct);
                    if (archiveSeries is null || archiveSeries.Episodes.Count == 0)
                    {
                        skipped++;
                        continue;
                    }

                    var isEpisodic = archiveSeries.Episodes.Count > 1;

                    //quick duplicate check for single-file anime before hitting AniList
                    if (!isEpisodic)
                    {
                        var singleExists = await _context.MediaItems
                            .AnyAsync(m => m.ExternalId == archiveSeries.Identifier, ct);
                        if (singleExists)
                        {
                            skipped++;
                            continue;
                        }
                    }

                    AniListAnimeResult? aniList = null;
                    try
                    {
                        aniList = await _aniListService.FindAnimeDetailsAsync(
                            archiveSeries.Title,
                            archiveSeries.ReleaseYear,
                            isEpisodic: isEpisodic,
                            ct: ct
                        );
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "AniList lookup failed for {Title}", archiveSeries.Title);
                    }

                    if (requireAniList && aniList is null)
                    {
                        skipped++;
                        continue;
                    }

                    var outcome = await SaveAnimeAsync(archiveSeries, aniList, isEpisodic, isVerified: false, ct);
                    if (outcome.Conflict || (!outcome.CreatedNew && outcome.EpisodesAdded == 0))
                        skipped++;
                    else
                        added++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Failed to import anime archive item {Identifier}", doc.Identifier);
                    _context.ChangeTracker.Clear();
                    failed++;
                }
            }

            return new ImportSummary(added, skipped, failed);
        }

        public async Task<SingleAnimeImportResult> ImportSingleAnimeAsync(
            string archiveIdentifier,
            int? aniListId = null,
            bool markAsVerified = true,
            CancellationToken ct = default)
        {
            var cleanId = NormalizeArchiveIdentifier(archiveIdentifier);
            if (string.IsNullOrWhiteSpace(cleanId))
                return new SingleAnimeImportResult(false, 400, "Empty archiveIdentifier.");

            var archiveSeries = await _archiveService.GetSeriesDetailsAsync(cleanId, defaultSeasonNumber: 1, ct);
            if (archiveSeries is null || archiveSeries.Episodes.Count == 0)
            {
                return new SingleAnimeImportResult(
                    false,
                    404,
                    $"'{cleanId}' was not found on archive.org, or it does not contain any .mp4 files."
                );
            }

            var isEpisodic = archiveSeries.Episodes.Count > 1;

            if (!isEpisodic)
            {
                var exists = await _context.MediaItems.AnyAsync(m => m.ExternalId == cleanId, ct);
                if (exists)
                    return new SingleAnimeImportResult(false, 409, $"The anime '{cleanId}' is already in the database.");
            }

            AniListAnimeResult? aniList;
            if (aniListId is > 0)
            {
                aniList = await _aniListService.GetAnimeDetailsByIdAsync(aniListId.Value, ct);
                if (aniList is null)
                    return new SingleAnimeImportResult(false, 404, $"Anime with AniList ID {aniListId.Value} not found.");
            }
            else
            {
                aniList = await _aniListService.FindAnimeDetailsAsync(
                    archiveSeries.Title,
                    archiveSeries.ReleaseYear,
                    isEpisodic: isEpisodic,
                    ct: ct
                );
            }

            var isVerified = markAsVerified && aniList is not null;
            var outcome = await SaveAnimeAsync(archiveSeries, aniList, isEpisodic, isVerified, ct);

            if (outcome.Conflict)
            {
                return new SingleAnimeImportResult(
                    false,
                    409,
                    $"Existing anime '{outcome.MediaItem.Title}' conflicts with single-file vs episodic structure."
                );
            }

            var statusCode = outcome.CreatedNew ? StatusCodes.Status201Created : StatusCodes.Status200OK;
            var msg = isEpisodic
                ? $"The anime series '{outcome.MediaItem.Title}' has been {(outcome.CreatedNew ? "imported" : "updated")} ({outcome.EpisodesAdded} episode(s) added)."
                : $"The anime '{outcome.MediaItem.Title}' has been successfully imported.";

            return new SingleAnimeImportResult(
                Success: true,
                StatusCode: statusCode,
                Message: msg,
                MediaItemId: outcome.MediaItem.Id,
                Title: outcome.MediaItem.Title,
                AniListMatched: aniList is not null,
                AniListId: aniList?.AniListId,
                IsEpisodic: isEpisodic,
                EpisodesAdded: outcome.EpisodesAdded
            );
        }

        private async Task<AnimeSaveOutcome> SaveAnimeAsync(
            ArchiveSeriesResult archiveSeries,
            AniListAnimeResult? aniList,
            bool isEpisodic,
            bool isVerified,
            CancellationToken ct)
        {
            var externalId = isEpisodic
                ? (aniList is not null ? $"anilist:{aniList.AniListId}" : $"archive-anime:{archiveSeries.Identifier}")
                : archiveSeries.Identifier;

            var mediaItem = await _context.MediaItems
                .Include(m => m.Seasons)
                .ThenInclude(s => s.Episodes)
                .FirstOrDefaultAsync(m => m.ExternalId == externalId, ct);

            var createdNew = false;

            if (mediaItem is not null)
            {
                if (!isEpisodic || !string.IsNullOrEmpty(mediaItem.HlsPlaylistUrl))
                    return new AnimeSaveOutcome(mediaItem, false, 0, Conflict: true);
            }
            else
            {
                createdNew = true;
                var fullDesc = aniList?.Description ?? archiveSeries.Description;
                var shortDesc = Truncate(fullDesc, 200);

                DateOnly? releaseDate = aniList?.ReleaseDate
                    ?? (archiveSeries.ReleaseYear is >= 1888 and <= 2100
                        ? new DateOnly(archiveSeries.ReleaseYear.Value, 1, 1)
                        : null);

                var firstEp = archiveSeries.Episodes[0];

                mediaItem = new MediaItem
                {
                    Id = Guid.NewGuid(),
                    ExternalId = externalId,
                    IsVerified = isVerified,
                    Type = MediaItem.MediaType.Anime,
                    Title = aniList?.Title ?? archiveSeries.Title,
                    OriginalTitle = aniList?.OriginalTitle ?? archiveSeries.Title,
                    ShortDescription = shortDesc,
                    FullDescription = fullDesc,
                    DurationInSeconds = aniList?.DurationInSeconds ?? firstEp.DurationSeconds ?? 0,
                    ReleaseDate = releaseDate,
                    AddedDate = DateTime.UtcNow,
                    PosterUrl = aniList?.PosterUrl ?? archiveSeries.FallbackPosterUrl,
                    BackdropUrl = aniList?.BackdropUrl ?? archiveSeries.FallbackPosterUrl,
                    HlsPlaylistUrl = isEpisodic ? null : firstEp.VideoUrl,
                    Screenplay = aniList?.Screenplay,
                    Countries = aniList?.Countries ?? ["Japan"],
                    Tags = aniList?.Tags ?? ["anime"]
                };

                if (aniList is not null)
                {
                    foreach (var aniGenre in aniList.Genres)
                    {
                        var genre = await GetOrCreateGenreAsync(aniGenre.Name, aniGenre.Slug, ct);
                        if (genre is not null && !mediaItem.Genres.Contains(genre))
                            mediaItem.Genres.Add(genre);
                    }

                    foreach (var group in aniList.People.GroupBy(p => p.AniListId))
                    {
                        var first = group.First();
                        var roles = group.Select(p => p.Role).Distinct().ToList();

                        var actor = await GetOrCreateAniListActorAsync(first, roles, ct);
                        if (!mediaItem.Actors.Contains(actor))
                            mediaItem.Actors.Add(actor);
                    }
                }
                else
                {
                    var animationGenre = await GetOrCreateGenreAsync("Animation", "animation", ct);
                    if (animationGenre is not null)
                        mediaItem.Genres.Add(animationGenre);
                }

                _context.MediaItems.Add(mediaItem);
            }

            var episodesAdded = 0;

            if (isEpisodic)
            {
                var groups = archiveSeries.Episodes
                    .GroupBy(e => e.SeasonNumber)
                    .OrderBy(g => g.Key);

                foreach (var seasonGroup in groups)
                {
                    var seasonNumber = seasonGroup.Key;
                    var season = mediaItem.Seasons.FirstOrDefault(s => s.SeasonNumber == seasonNumber);
                    if (season is null)
                    {
                        DateTime? releaseUtc = mediaItem.ReleaseDate.HasValue
                            ? new DateTime(
                                mediaItem.ReleaseDate.Value.Year,
                                mediaItem.ReleaseDate.Value.Month,
                                mediaItem.ReleaseDate.Value.Day,
                                0, 0, 0, DateTimeKind.Utc)
                            : null;

                        season = new Season
                        {
                            Id = Guid.NewGuid(),
                            MediaItemId = mediaItem.Id,
                            SeasonNumber = seasonNumber,
                            Title = seasonNumber == 0 ? "Specials" : $"Season {seasonNumber}",
                            ReleaseDate = releaseUtc
                        };

                        mediaItem.Seasons.Add(season);
                        _context.Seasons.Add(season);
                    }

                    var existingEpNumbers = season.Episodes.Select(e => e.EpisodeNumber).ToHashSet();

                    foreach (var archiveEp in seasonGroup.OrderBy(e => e.EpisodeNumber))
                    {
                        if (!existingEpNumbers.Add(archiveEp.EpisodeNumber))
                            continue;

                        var episode = new Episode
                        {
                            Id = Guid.NewGuid(),
                            SeasonId = season.Id,
                            EpisodeNumber = archiveEp.EpisodeNumber,
                            Title = archiveEp.Title,
                            DurationInSeconds = archiveEp.DurationSeconds ?? aniList?.DurationInSeconds ?? 0,
                            ThumbnailUrl = aniList?.BackdropUrl ?? aniList?.PosterUrl ?? archiveSeries.FallbackPosterUrl,
                            HlsPlaylistUrl = archiveEp.VideoUrl
                        };

                        season.Episodes.Add(episode);
                        _context.Episodes.Add(episode);
                        episodesAdded++;
                    }

                    season.EpisodeCount = season.Episodes.Count;
                }
            }

            await _context.SaveChangesAsync(ct);
            return new AnimeSaveOutcome(mediaItem, createdNew, episodesAdded, Conflict: false);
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

        private async Task<Actor> GetOrCreateAniListActorAsync(
            AniListPersonResult person,
            List<ActorRole> roles,
            CancellationToken ct)
        {
            var externalId = $"anilist:{person.AniListId}";
            var safeName = Truncate(person.Name, 300);

            var existing = await _context.Actors
                .FirstOrDefaultAsync(a => a.ExternalId == externalId, ct);

            if (existing is not null)
            {
                foreach (var role in roles)
                {
                    if (!existing.Roles.Contains(role))
                        existing.Roles.Add(role);
                }

                existing.FullBio ??= person.Bio;
                existing.ShortBio ??= BuildShortBio(person.Bio);
                existing.Nationality ??= person.Nationality;
                existing.BirthDate ??= person.BirthDate;
                existing.StartOfCareer ??= person.StartOfCareer;
                existing.EndOfCareer ??= person.EndOfCareer;
                existing.ActorImageUrl ??= person.ImageUrl;
                existing.LastEnrichedAt ??= DateTime.UtcNow;

                return existing;
            }

            var actor = new Actor
            {
                Id = Guid.NewGuid(),
                ExternalId = externalId,
                Name = safeName,
                ShortBio = BuildShortBio(person.Bio),
                FullBio = person.Bio,
                Nationality = person.Nationality,
                ActorImageUrl = person.ImageUrl,
                BirthDate = person.BirthDate,
                StartOfCareer = person.StartOfCareer,
                EndOfCareer = person.EndOfCareer,
                LastEnrichedAt = DateTime.UtcNow,
                Roles = roles
            };

            _context.Actors.Add(actor);
            return actor;
        }

        private static string? BuildShortBio(string? fullBio)
        {
            if (string.IsNullOrWhiteSpace(fullBio)) return null;

            var normalized = Regex.Replace(fullBio, @"\s+", " ").Trim();
            if (normalized.Length <= ShortBioMaxLength)
                return normalized;

            var slice = normalized[..ShortBioMaxLength];
            var matches = SentenceEndRegex.Matches(slice);
            for (var i = matches.Count - 1; i >= 0; i--)
            {
                if (matches[i].Index >= 80)
                    return slice[..(matches[i].Index + 1)].Trim();
            }

            var cutLimit = ShortBioMaxLength - 3;
            var lastSpace = normalized.LastIndexOf(' ', cutLimit);
            var cutIndex = lastSpace >= 80 ? lastSpace : cutLimit;
            return normalized[..cutIndex].TrimEnd(' ', ',', ';', '-') + "...";
        }

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var clean = Regex.Replace(value.Trim(), @"\s+", " ");
            return clean.Length <= maxLength ? clean : clean[..(maxLength - 3)] + "...";
        }

        private static string NormalizeArchiveIdentifier(string input)
        {
            var trimmed = input.Trim().TrimEnd('/');
            var marker = "/details/";
            var idx = trimmed.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            return idx >= 0 ? trimmed[(idx + marker.Length)..].Split('/')[0] : trimmed;
        }

        private sealed record AnimeSaveOutcome(
            MediaItem MediaItem,
            bool CreatedNew,
            int EpisodesAdded,
            bool Conflict
        );
    }
}
