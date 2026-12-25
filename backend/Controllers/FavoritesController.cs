using System.Security.Claims;
using backend.DTO.Favorite;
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
    public class FavoritesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public FavoritesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Favorites
        [HttpGet]
        public async Task<ActionResult<IEnumerable<FavoriteDto>>> GetFavorites()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var favorites = await _context.UserFavorites
            .Where(f => f.UserId == userId.Value)
            .OrderByDescending(f => f.AddedAt)
            .Select(f => new FavoriteDto
            (
                f.MediaItemId,
                f.MediaItem.Title,
                f.MediaItem.PosterUrl,
                f.MediaItem.ReleaseDate,
                f.MediaItem.Ratings.Any(r => r.Score != null)
                    ? (double?)Math.Round(f.MediaItem.Ratings.Average(r => r.Score)!.Value, 1)
                    : null,
                f.MediaItem.Genres.Select(g => g.Name).ToList(),
                f.AddedAt
            ))
            .ToListAsync();

            return Ok(favorites);
        }

        // POST: api/Favorites/{mediaItemId}
        [HttpPost("{mediaItemId}")]
        public async Task<IActionResult> AddFavorite(Guid mediaItemId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var mediaExists = await _context.MediaItems.AnyAsync(m => m.Id == mediaItemId);
            if (!mediaExists)
            {
                return NotFound($"MediaItem with ID '{mediaItemId}' does not exist.");
            }

            var alreadyExists = await _context.UserFavorites.AnyAsync(f =>
                f.UserId == userId.Value && f.MediaItemId == mediaItemId);

            if (alreadyExists)
            {
                return NoContent();
            }

            var favorite = new UserFavorite
            {
                UserId = userId.Value,
                MediaItemId = mediaItemId,
                AddedAt = DateTime.UtcNow
            };

            _context.UserFavorites.Add(favorite);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Favorites/{mediaItemId}
        [HttpDelete("{mediaItemId}")]
        public async Task<IActionResult> RemoveFavorite(Guid mediaItemId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var favorite = await _context.UserFavorites
                .FirstOrDefaultAsync(f => f.UserId == userId.Value && f.MediaItemId == mediaItemId);

            if (favorite == null)
            {
                return NotFound();
            }

            _context.UserFavorites.Remove(favorite);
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