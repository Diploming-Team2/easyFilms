using backend.Infrastructure;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public record ImportSummary(int Added, int Skipped, int Failed, int ClassifiedAsAnime = 0);

    public record SingleImportResult(
        bool Success,
        int StatusCode,
        string Message,
        Guid? MediaItemId = null,
        string? Title = null,
        string? MediaType = null,
        bool TmdbMatched = false
    );

    public class MovieImportService
    {
        private readonly ArchiveOrgService _archiveService;
        private readonly TmdbService _tmdbService;
        private readonly AppDbContext _context;
        private readonly ILogger<MovieImportService> _logger;

        public MovieImportService(
            ArchiveOrgService archiveService,
            TmdbService tmdbService,
            AppDbContext context,
            ILogger<MovieImportService> logger)
        {
            _archiveService = archiveService;
            _tmdbService = tmdbService;
            _context = context;
            _logger = logger;
        }

        public async Task<ImportSummary> ImportMoviesAsync(
            int count = 20,
            int page = 1,
            string? collection = "feature_films",
            string? topic = null,
            MediaItem.MediaType defaultType = MediaItem.MediaType.Movie,
            bool requireTmdb = false,
            ArchiveSortBy sortBy = ArchiveSortBy.Downloads)
        {
            var docs = await _archiveService.SearchByCollectionAsync(collection, topic, count, page, sortBy);
            int added = 0, skipped = 0, failed = 0, classifiedAsAnime = 0;
            var matchedTmdbIdsInBatch = new HashSet<int>();

            foreach (var doc in docs)
            {
                try
                {
                    // 1. check if we already have that film using ExternalId
                    var exists = await _context.MediaItems
                        .AnyAsync(m => m.ExternalId == doc.Identifier);

                    if (exists)
                    {
                        skipped++;
                        continue;
                    }

                    // 2. get .mp4 from archive.org
                    var archiveMovie = await _archiveService.GetMovieDetailsAsync(doc.Identifier);
                    if (archiveMovie is null)
                    {
                        skipped++;
                        continue;
                    }

                    // 3. search in TMDB (backup is archive.org)
                    TmdbMovieResult? tmdb = null;
                    try
                    {
                        var matchOptions = BuildTmdbMatchOptions(archiveMovie, defaultType);
                        tmdb = await _tmdbService.FindMovieDetailsAsync(
                            archiveMovie.Title,
                            archiveMovie.ReleaseYear,
                            matchOptions
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "TMDB lookup failed for {Title}", archiveMovie.Title);
                    }

                    if (requireTmdb && tmdb is null)
                    {
                        skipped++;
                        continue;
                    }

                    if (tmdb is not null)
                    {
                        if (!matchedTmdbIdsInBatch.Add(tmdb.TmdbId))
                        {
                            skipped++;
                            continue;
                        }

                        var resolvedType = ResolveMediaType(tmdb, defaultType);
                        if (await ExistsDuplicateMediaAsync(resolvedType, tmdb.Title, tmdb.ReleaseDate))
                        {
                            skipped++;
                            continue;
                        }
                    }

                    // 4. create and save MediaItem with genres & actors
                    var savedItem = await SaveMediaItemAsync(archiveMovie, tmdb, isVerified: false, defaultType: defaultType);
                    added++;

                    if (savedItem.Type == MediaItem.MediaType.Anime && defaultType != MediaItem.MediaType.Anime)
                        classifiedAsAnime++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to import archive item {Identifier}", doc.Identifier);
                    _context.ChangeTracker.Clear();
                    failed++;
                }
            }

            return new ImportSummary(added, skipped, failed, classifiedAsAnime);
        }

        public async Task<SingleImportResult> ImportSingleMovieAsync(
            string archiveIdentifier,
            int? tmdbId = null,
            bool markAsVerified = true,
            MediaItem.MediaType defaultType = MediaItem.MediaType.Movie)
        {
            var cleanId = NormalizeArchiveIdentifier(archiveIdentifier);
            if (string.IsNullOrWhiteSpace(cleanId))
                return new SingleImportResult(false, 400, "Empty archiveIdentifier.");

            var exists = await _context.MediaItems
                .AnyAsync(m => m.ExternalId == cleanId);

            if (exists)
                return new SingleImportResult(false, 409, $"The item '{cleanId}' is already in the database.");

            var archiveMovie = await _archiveService.GetMovieDetailsAsync(cleanId);
            if (archiveMovie is null)
                return new SingleImportResult(false, 404, $"'{cleanId}' was not found on archive.org, or it does not contain an .mp4 file.");

            TmdbMovieResult? tmdb;
            if (tmdbId is > 0)
            {
                tmdb = await _tmdbService.GetMovieDetailsByIdAsync(tmdbId.Value);
                if (tmdb is null)
                    return new SingleImportResult(false, 404, $"Movie with TMDB ID {tmdbId.Value} not found.");
            }
            else
            {
                var matchOptions = BuildTmdbMatchOptions(archiveMovie, defaultType);
                tmdb = await _tmdbService.FindMovieDetailsAsync(
                    archiveMovie.Title,
                    archiveMovie.ReleaseYear,
                    matchOptions
                );
            }

            if (tmdb is not null)
            {
                var resolvedType = ResolveMediaType(tmdb, defaultType);
                if (await ExistsDuplicateMediaAsync(resolvedType, tmdb.Title, tmdb.ReleaseDate))
                {
                    var yearSuffix = tmdb.ReleaseDate.HasValue ? $" ({tmdb.ReleaseDate.Value.Year})" : string.Empty;
                    return new SingleImportResult(
                        false,
                        409,
                        $"A {resolvedType.ToString().ToLowerInvariant()} titled '{tmdb.Title}'{yearSuffix} already exists in the database."
                    );
                }
            }

            //if tmdb not present then movie is not verified for safety reasons
            var isVerified = markAsVerified && tmdb is not null;
            var mediaItem = await SaveMediaItemAsync(archiveMovie, tmdb, isVerified, defaultType);

            return new SingleImportResult(
                Success: true,
                StatusCode: 201,
                Message: $"The {mediaItem.Type.ToString().ToLowerInvariant()} '{mediaItem.Title}' has been successfully imported.",
                MediaItemId: mediaItem.Id,
                Title: mediaItem.Title,
                MediaType: mediaItem.Type.ToString(),
                TmdbMatched: tmdb is not null
            );
        }

        private async Task<MediaItem> SaveMediaItemAsync(
            ArchiveMovieResult archiveMovie,
            TmdbMovieResult? tmdb,
            bool isVerified,
            MediaItem.MediaType defaultType = MediaItem.MediaType.Movie)
        {
            var fullDesc = tmdb?.Overview ?? archiveMovie.Description;
            var shortDesc = tmdb?.Tagline ?? Truncate(fullDesc, 200);

            DateOnly? releaseDate = tmdb?.ReleaseDate
                ?? (archiveMovie.ReleaseYear is >= 1888 and <= 2100
                    ? new DateOnly(archiveMovie.ReleaseYear.Value, 1, 1)
                    : null);

            var mediaItem = new MediaItem
            {
                Id = Guid.NewGuid(),
                ExternalId = archiveMovie.Identifier,
                IsVerified = isVerified,
                Type = ResolveMediaType(tmdb, defaultType),
                Title = tmdb?.Title ?? archiveMovie.Title,
                OriginalTitle = tmdb?.OriginalTitle ?? archiveMovie.Title,
                ShortDescription = shortDesc,
                FullDescription = fullDesc,
                DurationInSeconds = tmdb?.DurationInSeconds ?? archiveMovie.DurationSeconds ?? 0,
                ReleaseDate = releaseDate,
                AddedDate = DateTime.UtcNow,
                PosterUrl = tmdb?.PosterUrl ?? archiveMovie.FallbackPosterUrl,
                BackdropUrl = tmdb?.BackdropUrl ?? archiveMovie.FallbackPosterUrl,
                HlsPlaylistUrl = archiveMovie.VideoUrl,
                Screenplay = tmdb?.Screenplay,
                AgeRating = tmdb?.AgeRating,
                Countries = tmdb?.Countries ?? [],
                Tags = tmdb?.Tags ?? []
            };

            if (tmdb is not null)
            {
                foreach (var tmdbGenre in tmdb.Genres)
                {
                    var genre = await GetOrCreateGenreAsync(tmdbGenre.Name, tmdbGenre.Slug);
                    if (genre is not null && !mediaItem.Genres.Contains(genre))
                        mediaItem.Genres.Add(genre);
                }

                foreach (var group in tmdb.People.GroupBy(p => p.TmdbId))
                {
                    var first = group.First();
                    var roles = group.Select(p => p.Role).Distinct().ToList();

                    var actor = await GetOrCreateActorAsync(first.TmdbId, first.Name, first.ImageUrl, roles);
                    if (!mediaItem.Actors.Contains(actor))
                        mediaItem.Actors.Add(actor);
                }
            }

            _context.MediaItems.Add(mediaItem);
            await _context.SaveChangesAsync();
            return mediaItem;
        }

        private async Task<Genre?> GetOrCreateGenreAsync(string rawName, string rawSlug)
        {
            var name = rawName.Trim();
            var slug = rawSlug.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(slug)) return null;

            var existing = await _context.Genres
                .FirstOrDefaultAsync(g => g.Slug == slug || g.Name.ToLower() == name.ToLower());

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
            int tmdbId, string rawName, string? imageUrl, List<ActorRole> roles)
        {
            var externalId = $"tmdb:{tmdbId}";
            var safeName = Truncate(rawName.Trim(), 300);

            var existing = await _context.Actors
                .FirstOrDefaultAsync(a => a.ExternalId == externalId);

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

        private static TmdbMovieMatchOptions BuildTmdbMatchOptions(
            ArchiveMovieResult archiveMovie,
            MediaItem.MediaType defaultType)
        {
            var isAnimatedType = defaultType is MediaItem.MediaType.Cartoon or MediaItem.MediaType.Anime;
            return new TmdbMovieMatchOptions(
                ExpectedYear: archiveMovie.ReleaseYear,
                VideoDurationSeconds: archiveMovie.DurationSeconds,
                RequireAnimationGenre: isAnimatedType,
                PreferAnimationGenre: isAnimatedType,
                EnforceDurationCheck: true
            );
        }

        private async Task<bool> ExistsDuplicateMediaAsync(
            MediaItem.MediaType mediaType,
            string title,
            DateOnly? releaseDate)
        {
            if (string.IsNullOrWhiteSpace(title) || !releaseDate.HasValue)
                return false;

            var normalized = title.Trim().ToLower();
            return await _context.MediaItems.AnyAsync(
                m => m.Type == mediaType
                    && m.ReleaseDate == releaseDate
                    && m.Title.ToLower() == normalized
            );
        }

        private static MediaItem.MediaType ResolveMediaType(
            TmdbMovieResult? tmdb,
            MediaItem.MediaType defaultType)
        {
            if (defaultType == MediaItem.MediaType.Anime)
                return MediaItem.MediaType.Anime;

            var isAnimation = tmdb?.Genres.Any(g => g.Slug == "animation") ?? false;

            if (isAnimation || defaultType == MediaItem.MediaType.Cartoon)
            {
                var isJapan = tmdb?.Countries.Any(c =>
                    c.Equals("Japan", StringComparison.OrdinalIgnoreCase)) ?? false;
                var hasAnimeTag = tmdb?.Tags.Any(t =>
                    t.Equals("anime", StringComparison.OrdinalIgnoreCase)) ?? false;

                return (isJapan || hasAnimeTag)
                    ? MediaItem.MediaType.Anime
                    : MediaItem.MediaType.Cartoon;
            }

            return defaultType;
        }

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var clean = value.Trim();
            return clean.Length <= maxLength ? clean : clean[..(maxLength - 3)] + "...";
        }

        //allows the input of URL and name
        private static string NormalizeArchiveIdentifier(string input)
        {
            var trimmed = input.Trim().TrimEnd('/');
            var marker = "/details/";
            var idx = trimmed.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            return idx >= 0 ? trimmed[(idx + marker.Length)..].Split('/')[0] : trimmed;
        }
    }
}
