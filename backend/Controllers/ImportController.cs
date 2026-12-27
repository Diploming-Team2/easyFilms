using backend.DTO.Converters;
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

        public ImportController(MovieImportService importService)
        {
            _importService = importService;
        }

        [HttpPost("movies")]
        public async Task<IActionResult> ImportMovies(
            [FromQuery] int count = 20,
            [FromQuery] int page = 1)
        {
            if (count is < 1 or > 50)
                return BadRequest("The count parameter must be between 1 and 50.");

            if (page < 1)
                return BadRequest("The page parameter must be at least 1.");

            var summary = await _importService.ImportMoviesAsync(count, page);

            return Ok(new
            {
                message = $"Imported {summary.Added} films (skipped: {summary.Skipped}, failed: {summary.Failed}).",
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
                title = result.Title
            });
        }
    }
}
