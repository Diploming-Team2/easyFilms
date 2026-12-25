using System.Security.Claims;
using backend.DTO.WatchHistory;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class WatchHistoryController : ControllerBase
    {
        private readonly AppDbContext _context;

        public WatchHistoryController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/WatchHistory
        [HttpGet]
        public async Task<ActionResult<IEnumerable<WatchHistoryDto>>> GetWatchHistory()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var history = await _context.UserWatchHistories
                .Where(h => h.UserId == userId.Value)
                .OrderByDescending(h => h.LastWatchedAt)
                .Select(h => new WatchHistoryDto
                (
                    h.Id,
                    h.MediaItemId ?? h.Episode!.Season.MediaItemId,
                    h.MediaItem != null ? h.MediaItem.Title : h.Episode!.Season.MediaItem.Title,
                    h.MediaItem != null ? h.MediaItem.PosterUrl : h.Episode!.Season.MediaItem.PosterUrl,
                    h.MediaItem != null ? h.MediaItem.BackdropUrl : h.Episode!.Season.MediaItem.BackdropUrl,
                    h.MediaItem != null ? h.MediaItem.DurationInSeconds : h.Episode!.DurationInSeconds,
                    h.EpisodeId,
                    h.Episode != null ? h.Episode.Title : null,
                    h.Episode != null ? h.Episode.EpisodeNumber : null,
                    h.Episode != null ? h.Episode.Season.SeasonNumber : null,
                    h.SecondsWatched,
                    h.IsFinished,
                    h.LastWatchedAt
                ))
                .ToListAsync();

            return Ok(history);
        }

        // POST: api/WatchHistory (Upsert)
        [HttpPost]
        public async Task<ActionResult<WatchHistoryDto>> UpsertWatchHistory(WatchHistoryRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            if (dto.SecondsWatched < 0)
            {
                return BadRequest("SecondsWatched cannot be negative.");
            }

            if (dto.MediaItemId.HasValue == dto.EpisodeId.HasValue)
            {
                return BadRequest("Provide either MediaItemId or EpisodeId, but not both.");
            }

            if (dto.MediaItemId.HasValue)
            {
                var mediaExists = await _context.MediaItems.AnyAsync(m => m.Id == dto.MediaItemId.Value);
                if (!mediaExists)
                {
                    return NotFound($"MediaItem with ID '{dto.MediaItemId.Value}' does not exist.");
                }
            }
            else if (dto.EpisodeId.HasValue)
            {
                var episodeExists = await _context.Episodes.AnyAsync(e => e.Id == dto.EpisodeId.Value);
                if (!episodeExists)
                {
                    return NotFound($"Episode with ID '{dto.EpisodeId.Value}' does not exist.");
                }
            }

            var existing = await _context.UserWatchHistories.FirstOrDefaultAsync(h =>
                h.UserId == userId.Value &&
                h.MediaItemId == dto.MediaItemId &&
                h.EpisodeId == dto.EpisodeId);

            if (existing != null)
            {
                existing.SecondsWatched = dto.SecondsWatched;
                existing.IsFinished = dto.IsFinished;
                existing.LastWatchedAt = DateTime.UtcNow;
            }
            else
            {
                existing = new UserWatchHistory
                {
                    Id = Guid.NewGuid(),
                    UserId = userId.Value,
                    MediaItemId = dto.MediaItemId,
                    EpisodeId = dto.EpisodeId,
                    SecondsWatched = dto.SecondsWatched,
                    IsFinished = dto.IsFinished,
                    LastWatchedAt = DateTime.UtcNow
                };

                _context.UserWatchHistories.Add(existing);
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                existing.Id,
                existing.SecondsWatched,
                existing.IsFinished,
                existing.LastWatchedAt
            });
        }

        // DELETE: api/WatchHistory/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWatchHistory(Guid id)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var entry = await _context.UserWatchHistories
                .FirstOrDefaultAsync(h => h.Id == id && h.UserId == userId.Value);

            if (entry == null)
            {
                return NotFound();
            }

            _context.UserWatchHistories.Remove(entry);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private Guid? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
        }
    }
}