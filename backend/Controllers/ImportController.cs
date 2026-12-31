using backend.DTO.Converters;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ImportController : ControllerBase
    {
        private readonly MovieImportService _importService;
        private readonly AnimeImportService _animeImportService;
        private readonly SeriesImportService _seriesImportService;
        private readonly ActorEnrichmentService _actorEnrichmentService;
        private readonly YouTubeImportService _youTubeImportService;

        public ImportController(
            MovieImportService importService,
            AnimeImportService animeImportService,
            SeriesImportService seriesImportService,
            ActorEnrichmentService actorEnrichmentService,
            YouTubeImportService youTubeImportService)
        {
            _importService = importService;
            _animeImportService = animeImportService;
            _seriesImportService = seriesImportService;
            _actorEnrichmentService = actorEnrichmentService;
            _youTubeImportService = youTubeImportService;
        }

        [HttpPost("movies")]
        public async Task<IActionResult> ImportMovies(
            [FromQuery] int count = 20,
            [FromQuery] int page = 1,
            [FromQuery] bool requireTmdb = true,
            [FromQuery] string sortBy = "downloads")
        {
            if (count is < 1 or > 200)
                return BadRequest("The count parameter must be between 1 and 200.");

            if (page < 1)
                return BadRequest("The page parameter must be at least 1.");

            if (!Enum.TryParse<ArchiveSortBy>(sortBy, ignoreCase: true, out var parsedSort))
                return BadRequest("Invalid sortBy value. Allowed values: 'downloads', 'date'.");

            var summary = await _importService.ImportMoviesAsync(
                count: count,
                page: page,
                requireTmdb: requireTmdb,
                sortBy: parsedSort
            );

            return Ok(new
            {
                message = $"Imported {summary.Added} films (skipped: {summary.Skipped}, failed: {summary.Failed}).",
                sortBy = parsedSort.ToString().ToLowerInvariant(),
                summary
            });
        }

        [HttpPost("movies/single")]
        public async Task<IActionResult> ImportSingleMovie([FromBody] ImportSingleMovieRequest request)
        {
            var result = await _importService.ImportSingleMovieAsync(
                request.ArchiveIdentifier,
                request.TmdbId,
                request.MarkAsVerified
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return StatusCode(StatusCodes.Status201Created, new
            {
                message = result.Message,
                mediaItemId = result.MediaItemId,
                title = result.Title,
                mediaType = result.MediaType,
                tmdbMatched = result.TmdbMatched
            });
        }

        [HttpPost("cartoons")]
        public async Task<IActionResult> ImportCartoons(
            [FromQuery] int count = 20,
            [FromQuery] int page = 1,
            [FromQuery] string? collection = "animationandcartoons",
            [FromQuery] string? topic = null,
            [FromQuery] bool requireTmdb = true,
            [FromQuery] string sortBy = "downloads")
        {
            if (count is < 1 or > 200)
                return BadRequest("The count parameter must be between 1 and 200.");

            if (page < 1)
                return BadRequest("The page parameter must be at least 1.");

            if (!Enum.TryParse<ArchiveSortBy>(sortBy, ignoreCase: true, out var parsedSort))
                return BadRequest("Invalid sortBy value. Allowed values: 'downloads', 'date'.");

            var summary = await _importService.ImportMoviesAsync(
                count: count,
                page: page,
                collection: collection,
                topic: topic,
                defaultType: MediaItem.MediaType.Cartoon,
                requireTmdb: requireTmdb,
                sortBy: parsedSort
            );

            var cartoonsCount = summary.Added - summary.ClassifiedAsAnime;

            return Ok(new
            {
                message = $"Imported {summary.Added} items ({cartoonsCount} cartoons, classified as anime: {summary.ClassifiedAsAnime}, skipped: {summary.Skipped}, failed: {summary.Failed}).",
                sortBy = parsedSort.ToString().ToLowerInvariant(),
                summary = new
                {
                    added = summary.Added,
                    cartoons = cartoonsCount,
                    classifiedAsAnime = summary.ClassifiedAsAnime,
                    skipped = summary.Skipped,
                    failed = summary.Failed
                }
            });
        }

        [HttpPost("cartoons/single")]
        public async Task<IActionResult> ImportSingleCartoon([FromBody] ImportSingleMovieRequest request)
        {
            var result = await _importService.ImportSingleMovieAsync(
                request.ArchiveIdentifier,
                request.TmdbId,
                request.MarkAsVerified,
                defaultType: MediaItem.MediaType.Cartoon
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return StatusCode(StatusCodes.Status201Created, new
            {
                message = result.Message,
                mediaItemId = result.MediaItemId,
                title = result.Title,
                mediaType = result.MediaType,
                tmdbMatched = result.TmdbMatched
            });
        }

        [HttpPost("anime")]
        public async Task<IActionResult> ImportAnime(
            [FromQuery] int count = 15,
            [FromQuery] int page = 1,
            [FromQuery] string? collection = null,
            [FromQuery] string? topic = "anime",
            [FromQuery] bool requireAniList = true,
            [FromQuery] string sortBy = "downloads",
            CancellationToken ct = default)
        {
            if (count is < 1 or > 30)
                return BadRequest("The count parameter must be between 1 and 30.");

            if (page < 1)
                return BadRequest("The page parameter must be at least 1.");

            if (!Enum.TryParse<ArchiveSortBy>(sortBy, ignoreCase: true, out var parsedSort))
                return BadRequest("Invalid sortBy value. Allowed values: 'downloads', 'date'.");

            var summary = await _animeImportService.ImportAnimeBatchAsync(
                count: count,
                page: page,
                collection: collection,
                topic: topic,
                requireAniList: requireAniList,
                sortBy: parsedSort,
                ct: ct
            );

            return Ok(new
            {
                message = $"Imported {summary.Added} anime (skipped: {summary.Skipped}, failed: {summary.Failed}).",
                sortBy = parsedSort.ToString().ToLowerInvariant(),
                summary = new
                {
                    added = summary.Added,
                    skipped = summary.Skipped,
                    failed = summary.Failed
                }
            });
        }

        [HttpPost("anime/single")]
        public async Task<IActionResult> ImportSingleAnime(
            [FromBody] ImportSingleAnimeRequest request,
            CancellationToken ct = default)
        {
            var result = await _animeImportService.ImportSingleAnimeAsync(
                request.ArchiveIdentifier,
                request.AniListId,
                request.MarkAsVerified,
                ct
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return StatusCode(result.StatusCode, new
            {
                message = result.Message,
                mediaItemId = result.MediaItemId,
                title = result.Title,
                aniListMatched = result.AniListMatched,
                aniListId = result.AniListId,
                isEpisodic = result.IsEpisodic,
                episodesAdded = result.EpisodesAdded
            });
        }

        [HttpPost("series")]
        public async Task<IActionResult> ImportSeries(
            [FromQuery] int count = 10,
            [FromQuery] int page = 1,
            [FromQuery] string? collection = "classic_tv",
            [FromQuery] string? topic = null,
            [FromQuery] int minEpisodes = 2,
            [FromQuery] bool requireTmdb = true,
            [FromQuery] string sortBy = "downloads",
            CancellationToken ct = default)
        {
            if (count is < 1 or > 30)
                return BadRequest("The count parameter must be between 1 and 30.");

            if (page < 1)
                return BadRequest("The page parameter must be at least 1.");

            if (minEpisodes < 1)
                return BadRequest("The minEpisodes parameter must be at least 1.");

            if (!Enum.TryParse<ArchiveSortBy>(sortBy, ignoreCase: true, out var parsedSort))
                return BadRequest("Invalid sortBy value. Allowed values: 'downloads', 'date'.");

            var summary = await _seriesImportService.ImportSeriesBatchAsync(
                count: count,
                page: page,
                collection: collection,
                topic: topic,
                minEpisodes: minEpisodes,
                requireTmdb: requireTmdb,
                sortBy: parsedSort,
                ct: ct
            );

            return Ok(new
            {
                message = $"Series batch finished: {summary.SeriesAdded} added, {summary.SeriesUpdated} updated, {summary.EpisodesAdded} episodes added (skipped: {summary.Skipped}, failed: {summary.Failed}).",
                sortBy = parsedSort.ToString().ToLowerInvariant(),
                summary
            });
        }

        [HttpPost("series/single")]
        public async Task<IActionResult> ImportSingleSeries(
            [FromBody] ImportSingleSeriesRequest request,
            CancellationToken ct = default)
        {
            var result = await _seriesImportService.ImportSingleSeriesAsync(
                request.ArchiveIdentifier,
                request.TmdbTvId,
                request.DefaultSeasonNumber,
                request.MediaTypeOverride,
                request.MarkAsVerified,
                ct
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return StatusCode(result.StatusCode, new
            {
                message = result.Message,
                mediaItemId = result.MediaItemId,
                title = result.Title,
                mediaType = result.MediaType,
                createdNewSeries = result.CreatedNewSeries,
                tmdbMatched = result.TmdbMatched,
                tmdbTvId = result.TmdbTvId,
                seasonsCreated = result.SeasonsCreated,
                episodesAdded = result.EpisodesAdded,
                episodesSkipped = result.EpisodesSkipped
            });
        }

        [HttpPost("actors/enrich")]
        public async Task<IActionResult> EnrichActors(
            [FromQuery] int count = 50,
            [FromQuery] bool onlyMissing = true,
            CancellationToken ct = default)
        {
            if (count is < 1 or > 100)
                return BadRequest("The count parameter must be between 1 and 100.");

            var summary = await _actorEnrichmentService.EnrichActorsBatchAsync(count, onlyMissing, ct);

            return Ok(new
            {
                message = $"Enriched {summary.Updated} of {summary.Processed} actors (skipped: {summary.Skipped}, failed: {summary.Failed}, remaining: {summary.Remaining}).",
                summary
            });
        }

        [HttpPost("actors/{id:guid}/enrich")]
        public async Task<IActionResult> EnrichSingleActor(
            Guid id,
            [FromQuery] bool force = true,
            CancellationToken ct = default)
        {
            var result = await _actorEnrichmentService.EnrichActorByIdAsync(id, force, ct);

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return Ok(new
            {
                message = result.Message,
                actorId = result.ActorId,
                name = result.Name,
                updated = result.Updated,
                tmdbMatched = result.TmdbMatched,
                wikidataMatched = result.WikidataMatched
            });
        }

        [HttpPost("youtube/search")]
        public async Task<IActionResult> ImportYouTubeSearch(
            [FromQuery] string query = "full movie public domain",
            [FromQuery] int count = 15,
            [FromQuery] string mediaType = "Movie",
            [FromQuery] string duration = "long",
            [FromQuery] string license = "any",
            [FromQuery] string? channelId = null,
            [FromQuery] bool? requireTmdb = null,
            [FromQuery] bool? skipCompilations = null,
            [FromQuery] string? pageToken = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(query))
                return BadRequest("The query parameter cannot be empty.");

            if (count is < 1 or > 50)
                return BadRequest("The count parameter must be between 1 and 50.");

            if (!Enum.TryParse<MediaItem.MediaType>(mediaType, ignoreCase: true, out var parsedType))
                return BadRequest($"Invalid mediaType '{mediaType}'.");

            var allowedDurations = new[] { "any", "short", "medium", "long" };
            var normalizedDuration = duration.Trim().ToLowerInvariant();
            if (!allowedDurations.Contains(normalizedDuration))
                return BadRequest("Invalid duration. Allowed values: 'any', 'short', 'medium', 'long'.");

            var normalizedLicense = license.Trim();
            if (normalizedLicense.Equals("creativecommon", StringComparison.OrdinalIgnoreCase))
                normalizedLicense = "creativeCommon";
            else if (normalizedLicense.Equals("any", StringComparison.OrdinalIgnoreCase))
                normalizedLicense = "any";
            else if (normalizedLicense.Equals("youtube", StringComparison.OrdinalIgnoreCase))
                normalizedLicense = "youtube";
            else
                return BadRequest("Invalid license. Allowed values: 'any', 'creativeCommon', 'youtube'.");

            var shouldRequireTmdb = requireTmdb
                ?? parsedType is not (MediaItem.MediaType.Trailer or MediaItem.MediaType.Interview);

            var shouldSkipCompilations = skipCompilations
                ?? parsedType is not (MediaItem.MediaType.Trailer or MediaItem.MediaType.Interview);

            var result = await _youTubeImportService.ImportFromSearchAsync(
                query: query,
                count: count,
                defaultType: parsedType,
                duration: normalizedDuration,
                license: normalizedLicense,
                channelId: channelId,
                requireTmdb: shouldRequireTmdb,
                skipCompilations: shouldSkipCompilations,
                pageToken: pageToken,
                ct: ct
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return Ok(new
            {
                message = result.Message,
                nextPageToken = result.NextPageToken,
                summary = new
                {
                    added = result.Added,
                    classifiedAsAnime = result.ClassifiedAsAnime,
                    skipped = result.Skipped,
                    skippedCompilations = result.SkippedCompilations,
                    skippedDuplicates = result.SkippedDuplicates,
                    skippedNoTmdbMatch = result.SkippedNoTmdbMatch,
                    failed = result.Failed
                }
            });
        }

        [HttpPost("youtube/playlist")]
        public async Task<IActionResult> ImportYouTubePlaylist(
            [FromQuery] string playlistId,
            [FromQuery] int count = 20,
            [FromQuery] string mediaType = "Movie",
            [FromQuery] bool? requireTmdb = null,
            [FromQuery] bool? skipCompilations = null,
            [FromQuery] string? pageToken = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(playlistId))
                return BadRequest("The playlistId parameter is required.");

            if (count is < 1 or > 50)
                return BadRequest("The count parameter must be between 1 and 50.");

            if (!Enum.TryParse<MediaItem.MediaType>(mediaType, ignoreCase: true, out var parsedType))
                return BadRequest($"Invalid mediaType '{mediaType}'.");

            var shouldRequireTmdb = requireTmdb
                ?? parsedType is not (MediaItem.MediaType.Trailer or MediaItem.MediaType.Interview);

            var shouldSkipCompilations = skipCompilations
                ?? parsedType is not (MediaItem.MediaType.Trailer or MediaItem.MediaType.Interview);

            var result = await _youTubeImportService.ImportFromPlaylistAsync(
                playlistUrlOrId: playlistId,
                count: count,
                defaultType: parsedType,
                requireTmdb: shouldRequireTmdb,
                skipCompilations: shouldSkipCompilations,
                pageToken: pageToken,
                ct: ct
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return Ok(new
            {
                message = result.Message,
                nextPageToken = result.NextPageToken,
                summary = new
                {
                    added = result.Added,
                    classifiedAsAnime = result.ClassifiedAsAnime,
                    skipped = result.Skipped,
                    skippedCompilations = result.SkippedCompilations,
                    skippedDuplicates = result.SkippedDuplicates,
                    skippedNoTmdbMatch = result.SkippedNoTmdbMatch,
                    failed = result.Failed
                }
            });
        }

        [HttpPost("youtube/single")]
        public async Task<IActionResult> ImportSingleYouTube(
            [FromBody] ImportSingleYouTubeRequest request,
            CancellationToken ct = default)
        {
            if (!Enum.TryParse<MediaItem.MediaType>(request.MediaType, ignoreCase: true, out var parsedType))
                return BadRequest($"Invalid mediaType '{request.MediaType}'.");

            var result = await _youTubeImportService.ImportSingleVideoAsync(
                videoUrlOrId: request.VideoUrlOrId,
                defaultType: parsedType,
                tmdbId: request.TmdbId,
                markAsVerified: request.MarkAsVerified,
                ct: ct
            );

            if (!result.Success)
                return StatusCode(result.StatusCode, new { message = result.Message });

            return StatusCode(result.StatusCode, new
            {
                message = result.Message,
                mediaItemId = result.MediaItemId,
                title = result.Title,
                mediaType = result.MediaType,
                videoId = result.VideoId,
                embedUrl = result.EmbedUrl,
                tmdbMatched = result.TmdbMatched
            });
        }
    }
}
