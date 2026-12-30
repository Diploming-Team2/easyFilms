using backend.Infrastructure;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public record YouTubeBatchImportResult(
        bool Success,
        int StatusCode,
        string Message,
        int Added = 0,
        int Skipped = 0,
        int Failed = 0,
        int ClassifiedAsAnime = 0,
        int SkippedCompilations = 0,
        int SkippedDuplicates = 0,
        int SkippedNoTmdbMatch = 0,
        string? NextPageToken = null
    );

    public record SingleYouTubeImportResult(
        bool Success,
        int StatusCode,
        string Message,
        Guid? MediaItemId = null,
        string? Title = null,
        string? MediaType = null,
        string? VideoId = null,
        string? EmbedUrl = null,
        bool TmdbMatched = false
    );

    public class YouTubeImportService
    {
        private readonly YouTubeService _youTubeService;
        private readonly TmdbService _tmdbService;
        private readonly AppDbContext _context;
        private readonly ILogger<YouTubeImportService> _logger;

        public YouTubeImportService(
            YouTubeService youTubeService,
            TmdbService tmdbService,
            AppDbContext context,
            ILogger<YouTubeImportService> logger)
        {
            _youTubeService = youTubeService;
            _tmdbService = tmdbService;
            _context = context;
            _logger = logger;
        }

        public async Task<YouTubeBatchImportResult> ImportFromSearchAsync(
            string query,
            int count = 15,
            MediaItem.MediaType defaultType = MediaItem.MediaType.Movie,
            string duration = "long",
            string license = "any",
            string? channelId = null,
            bool requireTmdb = true,
            bool skipCompilations = true,
            string? pageToken = null,
            CancellationToken ct = default)
        {
            if (!_youTubeService.IsConfigured)
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status503ServiceUnavailable,
                    "YouTube Data API v3 is not configured. Set 'YouTube:ApiKey' in User Secrets or environment variables."
                );
            }

            if (defaultType == MediaItem.MediaType.Series)
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status400BadRequest,
                    "YouTube single-video batch import cannot use MediaType 'Series'. Use Movie, Trailer, Interview, Cartoon, or Anime."
                );
            }

            try
            {
                var page = await _youTubeService.SearchVideosAsync(
                    query,
                    count,
                    duration,
                    license,
                    channelId,
                    pageToken,
                    ct
                );

                return await ImportVideosBatchAsync(page.Videos, page.NextPageToken, defaultType, requireTmdb, skipCompilations, ct);
            }
            catch (HttpRequestException ex)
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status502BadGateway,
                    ex.Message
                );
            }
        }

        public async Task<YouTubeBatchImportResult> ImportFromPlaylistAsync(
            string playlistUrlOrId,
            int count = 20,
            MediaItem.MediaType defaultType = MediaItem.MediaType.Movie,
            bool requireTmdb = true,
            bool skipCompilations = true,
            string? pageToken = null,
            CancellationToken ct = default)
        {
            if (!_youTubeService.IsConfigured)
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status503ServiceUnavailable,
                    "YouTube Data API v3 is not configured. Set 'YouTube:ApiKey' in User Secrets or environment variables."
                );
            }

            if (defaultType == MediaItem.MediaType.Series)
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status400BadRequest,
                    "YouTube playlist batch import cannot use MediaType 'Series'. Use Movie, Trailer, Interview, Cartoon, or Anime."
                );
            }

            if (string.IsNullOrWhiteSpace(YouTubeService.ExtractPlaylistId(playlistUrlOrId)))
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status400BadRequest,
                    "Invalid YouTube playlist URL or ID."
                );
            }

            try
            {
                var page = await _youTubeService.GetPlaylistVideosAsync(playlistUrlOrId, count, pageToken, ct);
                return await ImportVideosBatchAsync(page.Videos, page.NextPageToken, defaultType, requireTmdb, skipCompilations, ct);
            }
            catch (HttpRequestException ex)
            {
                return new YouTubeBatchImportResult(
                    false,
                    StatusCodes.Status502BadGateway,
                    ex.Message
                );
            }
        }

        public async Task<SingleYouTubeImportResult> ImportSingleVideoAsync(
            string videoUrlOrId,
            MediaItem.MediaType defaultType = MediaItem.MediaType.Movie,
            int? tmdbId = null,
            bool markAsVerified = true,
            CancellationToken ct = default)
        {
            if (!_youTubeService.IsConfigured)
            {
                return new SingleYouTubeImportResult(
                    false,
                    StatusCodes.Status503ServiceUnavailable,
                    "YouTube Data API v3 is not configured. Set 'YouTube:ApiKey' in User Secrets or environment variables."
                );
            }

            if (defaultType == MediaItem.MediaType.Series)
            {
                return new SingleYouTubeImportResult(
                    false,
                    StatusCodes.Status400BadRequest,
                    "Series cannot have a direct video URL. Use Movie, Trailer, Interview, Cartoon, or Anime."
                );
            }

            var videoId = YouTubeService.ExtractVideoId(videoUrlOrId);
            if (string.IsNullOrWhiteSpace(videoId))
            {
                return new SingleYouTubeImportResult(
                    false,
                    StatusCodes.Status400BadRequest,
                    "Invalid YouTube video URL or 11-character video ID."
                );
            }

            var externalId = $"youtube:{videoId}";
            var exists = await _context.MediaItems.AnyAsync(m => m.ExternalId == externalId, ct);
            if (exists)
            {
                return new SingleYouTubeImportResult(
                    false,
                    StatusCodes.Status409Conflict,
                    $"YouTube video '{videoId}' is already in the database."
                );
            }

            YouTubeVideoResult? video;
            try
            {
                video = await _youTubeService.GetVideoByIdAsync(videoId, ct);
            }
            catch (HttpRequestException ex)
            {
                return new SingleYouTubeImportResult(false, StatusCodes.Status502BadGateway, ex.Message);
            }

            if (video is null)
            {
                return new SingleYouTubeImportResult(
                    false,
                    StatusCodes.Status404NotFound,
                    $"YouTube video '{videoId}' was not found, is private, or is age-restricted."
                );
            }

            if (!video.Embeddable)
            {
                return new SingleYouTubeImportResult(
                    false,
                    StatusCodes.Status422UnprocessableEntity,
                    $"YouTube video '{video.Title}' cannot be embedded on external websites."
                );
            }

            TmdbMovieResult? tmdb = null;
            if (tmdbId is > 0)
            {
                tmdb = await _tmdbService.GetMovieDetailsByIdAsync(tmdbId.Value, ct);
                if (tmdb is null)
                {
                    return new SingleYouTubeImportResult(
                        false,
                        StatusCodes.Status404NotFound,
                        $"Movie with TMDB ID {tmdbId.Value} not found."
                    );
                }
            }
            else if (defaultType != MediaItem.MediaType.Interview)
            {
                try
                {
                    var matchOptions = BuildTmdbMatchOptions(video, defaultType);
                    tmdb = await _tmdbService.FindMovieDetailsByCandidatesAsync(
                        video.SearchTitleCandidates,
                        matchOptions,
                        ct
                    );
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "TMDB lookup failed for YouTube video {VideoId}", video.VideoId);
                }
            }

            if (tmdb is not null)
            {
                var resolvedType = ResolveMediaType(tmdb, defaultType);
                var resolvedTitle = ResolveTitle(video, tmdb, resolvedType);
                var releaseDate = tmdb.ReleaseDate ?? video.PublishedDate;

                if (await ExistsDuplicateMediaAsync(resolvedType, resolvedTitle, releaseDate, ct))
                {
                    var yearSuffix = releaseDate.HasValue ? $" ({releaseDate.Value.Year})" : string.Empty;
                    return new SingleYouTubeImportResult(
                        false,
                        StatusCodes.Status409Conflict,
                        $"A {resolvedType.ToString().ToLowerInvariant()} titled '{resolvedTitle}'{yearSuffix} already exists in the database."
                    );
                }
            }

            //interviews don't depend on TMDB movie lookup, so admin markAsVerified applies directly to them.
            var isVerified = defaultType == MediaItem.MediaType.Interview
                ? markAsVerified
                : markAsVerified && tmdb is not null;

            var savedItem = await SaveYouTubeMediaItemAsync(video, tmdb, isVerified, defaultType, ct);

            return new SingleYouTubeImportResult(
                Success: true,
                StatusCode: StatusCodes.Status201Created,
                Message: $"YouTube {savedItem.Type.ToString().ToLowerInvariant()} '{savedItem.Title}' has been successfully imported.",
                MediaItemId: savedItem.Id,
                Title: savedItem.Title,
                MediaType: savedItem.Type.ToString(),
                VideoId: video.VideoId,
                EmbedUrl: video.EmbedUrl,
                TmdbMatched: tmdb is not null
            );
        }

        private async Task<YouTubeBatchImportResult> ImportVideosBatchAsync(
            List<YouTubeVideoResult> videos,
            string? nextPageToken,
            MediaItem.MediaType defaultType,
            bool requireTmdb,
            bool skipCompilations,
            CancellationToken ct)
        {
            int added = 0, skipped = 0, failed = 0, classifiedAsAnime = 0;
            int skippedCompilations = 0, skippedDuplicates = 0, skippedNoTmdbMatch = 0;
            var matchedTmdbIdsInBatch = new HashSet<int>();

            foreach (var video in videos)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    if (!video.Embeddable)
                    {
                        skipped++;
                        continue;
                    }

                    if (skipCompilations && video.IsLikelyCompilation)
                    {
                        skipped++;
                        skippedCompilations++;
                        continue;
                    }

                    var externalId = $"youtube:{video.VideoId}";
                    var exists = await _context.MediaItems.AnyAsync(m => m.ExternalId == externalId, ct);
                    if (exists)
                    {
                        skipped++;
                        skippedDuplicates++;
                        continue;
                    }

                    TmdbMovieResult? tmdb = null;
                    if (defaultType != MediaItem.MediaType.Interview)
                    {
                        try
                        {
                            var matchOptions = BuildTmdbMatchOptions(video, defaultType);
                            tmdb = await _tmdbService.FindMovieDetailsByCandidatesAsync(
                                video.SearchTitleCandidates,
                                matchOptions,
                                ct
                            );
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            _logger.LogWarning(ex, "TMDB lookup failed for YouTube video {VideoId}", video.VideoId);
                        }
                    }

                    if (requireTmdb && tmdb is null)
                    {
                        skipped++;
                        skippedNoTmdbMatch++;
                        continue;
                    }

                    if (tmdb is not null)
                    {
                        if (!matchedTmdbIdsInBatch.Add(tmdb.TmdbId))
                        {
                            skipped++;
                            skippedDuplicates++;
                            continue;
                        }

                        var resolvedType = ResolveMediaType(tmdb, defaultType);
                        var resolvedTitle = ResolveTitle(video, tmdb, resolvedType);
                        var releaseDate = tmdb.ReleaseDate ?? video.PublishedDate;

                        if (await ExistsDuplicateMediaAsync(resolvedType, resolvedTitle, releaseDate, ct))
                        {
                            skipped++;
                            skippedDuplicates++;
                            continue;
                        }
                    }

                    var saved = await SaveYouTubeMediaItemAsync(video, tmdb, isVerified: false, defaultType, ct);
                    added++;

                    if (saved.Type == MediaItem.MediaType.Anime && defaultType != MediaItem.MediaType.Anime)
                        classifiedAsAnime++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Failed to import YouTube video {VideoId}", video.VideoId);
                    _context.ChangeTracker.Clear();
                    failed++;
                }
            }

            return new YouTubeBatchImportResult(
                Success: true,
                StatusCode: StatusCodes.Status200OK,
                Message: $"Imported {added} YouTube item(s) (skipped: {skipped} [compilations: {skippedCompilations}, duplicates: {skippedDuplicates}, noTmdbMatch: {skippedNoTmdbMatch}], failed: {failed}).",
                Added: added,
                Skipped: skipped,
                Failed: failed,
                ClassifiedAsAnime: classifiedAsAnime,
                SkippedCompilations: skippedCompilations,
                SkippedDuplicates: skippedDuplicates,
                SkippedNoTmdbMatch: skippedNoTmdbMatch,
                NextPageToken: nextPageToken
            );
        }

        private static TmdbMovieMatchOptions BuildTmdbMatchOptions(
            YouTubeVideoResult video,
            MediaItem.MediaType defaultType)
        {
            var requireAnimation = defaultType is MediaItem.MediaType.Cartoon or MediaItem.MediaType.Anime;
            var preferAnimation = requireAnimation || HasAnimationSignal(video);

            return new TmdbMovieMatchOptions(
                ExpectedYear: video.ReleaseYear,
                VideoDurationSeconds: video.DurationSeconds,
                RequireAnimationGenre: requireAnimation,
                PreferAnimationGenre: preferAnimation,
                EnforceDurationCheck: defaultType != MediaItem.MediaType.Trailer
            );
        }

        private static bool HasAnimationSignal(YouTubeVideoResult video)
        {
            static bool ContainsAnimationKeyword(string? text) =>
                !string.IsNullOrWhiteSpace(text) &&
                (text.Contains("cartoon", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("animation", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("animated", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("anime", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("looney", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("terrytoon", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("noveltoon", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("merrie melodies", StringComparison.OrdinalIgnoreCase) ||
                 text.Contains("silly symphon", StringComparison.OrdinalIgnoreCase));

            return ContainsAnimationKeyword(video.Title)
                || ContainsAnimationKeyword(video.ChannelTitle)
                || video.Tags.Any(ContainsAnimationKeyword);
        }

        private async Task<bool> ExistsDuplicateMediaAsync(
            MediaItem.MediaType mediaType,
            string title,
            DateOnly? releaseDate,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(title) || !releaseDate.HasValue)
                return false;

            var normalized = title.Trim().ToLower();
            return await _context.MediaItems.AnyAsync(
                m => m.Type == mediaType
                    && m.ReleaseDate == releaseDate
                    && m.Title.ToLower() == normalized,
                ct
            );
        }

        private static string ResolveTitle(
            YouTubeVideoResult video,
            TmdbMovieResult? tmdb,
            MediaItem.MediaType resolvedType) =>
            resolvedType == MediaItem.MediaType.Trailer && tmdb is not null
                ? $"{tmdb.Title} (Trailer)"
                : tmdb?.Title ?? video.Title;

        private async Task<MediaItem> SaveYouTubeMediaItemAsync(
            YouTubeVideoResult video,
            TmdbMovieResult? tmdb,
            bool isVerified,
            MediaItem.MediaType defaultType,
            CancellationToken ct)
        {
            var resolvedType = ResolveMediaType(tmdb, defaultType);
            var title = ResolveTitle(video, tmdb, resolvedType);

            var fullDesc = tmdb?.Overview ?? video.Description;
            var shortDesc = tmdb?.Tagline ?? Truncate(fullDesc, 200);

            //for trailers & interviews, always keep the actual YouTube video duration rather than TMDB feature runtime
            var durationSeconds = resolvedType is MediaItem.MediaType.Trailer or MediaItem.MediaType.Interview
                ? video.DurationSeconds
                : (video.DurationSeconds > 0 ? video.DurationSeconds : tmdb?.DurationInSeconds ?? 0);

            var releaseDate = tmdb?.ReleaseDate ?? video.PublishedDate;

            var mergedTags = (tmdb?.Tags ?? [])
                .Concat(video.Tags)
                .Append("youtube")
                .Select(t => t.Trim())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToList();

            var mediaItem = new MediaItem
            {
                Id = Guid.NewGuid(),
                ExternalId = $"youtube:{video.VideoId}",
                IsVerified = isVerified,
                Type = resolvedType,
                Title = title,
                OriginalTitle = tmdb?.OriginalTitle ?? video.Title,
                ShortDescription = shortDesc,
                FullDescription = fullDesc,
                DurationInSeconds = durationSeconds,
                ReleaseDate = releaseDate,
                AddedDate = DateTime.UtcNow,
                PosterUrl = tmdb?.PosterUrl ?? video.ThumbnailUrl,
                BackdropUrl = tmdb?.BackdropUrl ?? video.ThumbnailUrl,
                HlsPlaylistUrl = video.EmbedUrl,
                Screenplay = tmdb?.Screenplay,
                AgeRating = tmdb?.AgeRating,
                Countries = tmdb?.Countries ?? [],
                Tags = mergedTags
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
            await _context.SaveChangesAsync(ct);
            return mediaItem;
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
            var safeName = Truncate(rawName.Trim(), 300);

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

        private static MediaItem.MediaType ResolveMediaType(
            TmdbMovieResult? tmdb,
            MediaItem.MediaType defaultType)
        {
            if (defaultType is MediaItem.MediaType.Trailer or MediaItem.MediaType.Interview or MediaItem.MediaType.Anime)
                return defaultType;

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
    }
}

