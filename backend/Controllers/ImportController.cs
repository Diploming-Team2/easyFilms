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
        private readonly ActorEnrichmentService _actorEnrichmentService;

        public ImportController(
            MovieImportService importService,
            ActorEnrichmentService actorEnrichmentService)
        {
            _importService = importService;
            _actorEnrichmentService = actorEnrichmentService;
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

        [HttpPost("cartoons")]
        public async Task<IActionResult> ImportCartoons(
            [FromQuery] int count = 20,
            [FromQuery] int page = 1,
            [FromQuery] string? collection = "animationandcartoons",
            [FromQuery] string? topic = null,
            [FromQuery] bool requireTmdb = true,
            [FromQuery] string sortBy = "downloads")
        {
            if (count is < 1 or > 50)
                return BadRequest("The count parameter must be between 1 and 50.");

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

            return Ok(new
            {
                message = $"Imported {summary.Added} cartoons (skipped: {summary.Skipped}, failed: {summary.Failed}).",
                sortBy = parsedSort.ToString().ToLowerInvariant(),
                summary
            });
        }

        [HttpPost("movie")]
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
                tmdbMatched = result.TmdbMatched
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
    }
}
