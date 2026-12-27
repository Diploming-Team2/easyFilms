using backend.DTO.Season;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SeasonsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SeasonsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Seasons
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SeasonDto>>> GetSeasons([FromQuery] Guid? mediaItemId)
        {
            var query = _context.Seasons.AsQueryable();

            if (mediaItemId.HasValue)
            {
                query = query.Where(s => s.MediaItemId == mediaItemId.Value);
            }

            var seasons = await query
                .OrderBy(s => s.SeasonNumber)
                .Select(s => new SeasonDto
                (
                    s.Id,
                    s.Title,
                    s.Description,
                    s.SeasonNumber,
                    s.EpisodeCount,
                    s.ReleaseDate,
                    s.FinishedDate,
                    s.MediaItemId
                ))
                .ToListAsync();

            return Ok(seasons);
        }

        // GET: api/Seasons/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<SeasonDto>> GetSeason(Guid id)
        {
            var season = await _context.Seasons
                .Where(s => s.Id == id)
                .Select(s => new SeasonDto
                (
                    s.Id,
                    s.Title,
                    s.Description,
                    s.SeasonNumber,
                    s.EpisodeCount,
                    s.ReleaseDate,
                    s.FinishedDate,
                    s.MediaItemId
                ))
                .FirstOrDefaultAsync();

            if (season == null)
            {
                return NotFound();
            }

            return Ok(season);
        }

        // POST: api/Seasons
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<SeasonDto>> PostSeason(CreateSeasonDto dto)
        {
            var mediaItem = await _context.MediaItems.FindAsync(dto.MediaItemId);
            if (mediaItem == null)
            {
                return BadRequest($"MediaItem with ID '{dto.MediaItemId}' does not exist.");
            }

            var allowsSeasons = mediaItem.Type is MediaItem.MediaType.Series
                or MediaItem.MediaType.Cartoon
                or MediaItem.MediaType.Anime;

            if (!allowsSeasons)
            {
                return BadRequest("Seasons can only be added to Series, Cartoon, or Anime.");
            }

            if (!string.IsNullOrEmpty(mediaItem.HlsPlaylistUrl))
            {
                return BadRequest("Cannot add seasons to a media item that already has a direct video URL.");
            }

            var seasonExists = await _context.Seasons.AnyAsync(s =>
                s.MediaItemId == dto.MediaItemId && s.SeasonNumber == dto.SeasonNumber);
            if (seasonExists)
            {
                return Conflict($"Season {dto.SeasonNumber} already exists for this series.");
            }

            var season = new Season
            {
                Id = Guid.NewGuid(),
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),
                SeasonNumber = dto.SeasonNumber,
                EpisodeCount = dto.EpisodeCount,
                ReleaseDate = dto.ReleaseDate,
                FinishedDate = dto.FinishedDate,
                MediaItemId = dto.MediaItemId
            };

            _context.Seasons.Add(season);
            await _context.SaveChangesAsync();

            var resultDto = new SeasonDto
            (
                season.Id,
                season.Title,
                season.Description,
                season.SeasonNumber,
                season.EpisodeCount,
                season.ReleaseDate,
                season.FinishedDate,
                season.MediaItemId
            );

            return CreatedAtAction(nameof(GetSeason), new { id = season.Id }, resultDto);
        }

        // PUT: api/Seasons/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutSeason(Guid id, UpdateSeasonDto dto)
        {
            var season = await _context.Seasons.FindAsync(id);
            if (season == null)
            {
                return NotFound();
            }

            if (dto.SeasonNumber.HasValue && dto.SeasonNumber.Value != season.SeasonNumber)
            {
                var duplicateExists = await _context.Seasons.AnyAsync(s =>
                    s.MediaItemId == season.MediaItemId &&
                    s.SeasonNumber == dto.SeasonNumber.Value &&
                    s.Id != id);

                if (duplicateExists)
                {
                    return Conflict($"Season {dto.SeasonNumber.Value} already exists for this series.");
                }

                season.SeasonNumber = dto.SeasonNumber.Value;
            }

            if (dto.Title != null)
            {
                season.Title = dto.Title.Trim();
            }

            if (dto.Description != null)
            {
                season.Description = dto.Description.Trim();
            }

            if (dto.EpisodeCount.HasValue)
            {
                season.EpisodeCount = dto.EpisodeCount.Value;
            }

            if (dto.ReleaseDate.HasValue)
            {
                season.ReleaseDate = dto.ReleaseDate.Value;
            }

            if (dto.FinishedDate.HasValue)
            {
                season.FinishedDate = dto.FinishedDate.Value;
            }

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Seasons/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteSeason(Guid id)
        {
            var season = await _context.Seasons.FindAsync(id);
            if (season == null)
            {
                return NotFound();
            }

            _context.Seasons.Remove(season);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}