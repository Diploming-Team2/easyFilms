using backend.DTO.Rating;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RatingsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RatingsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Ratings/{mediaItemId}
        [HttpGet("{mediaItemId}")]
        public async Task<ActionResult<RatingDto>> GetMyRating(Guid mediaItemId)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var score = await _context.Ratings
                .Where(r => r.MediaItemId == mediaItemId && r.ApplicationUserId == userId.Value)
                .Select(r => r.Score)
                .FirstOrDefaultAsync();

            return Ok(new RatingDto(mediaItemId, score));
        }

        // GET: api/Ratings
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RatingDto>>> GetMyRatings()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var ratings = await _context.Ratings
                .Where(r => r.ApplicationUserId == userId.Value)
                .Select(r => new RatingDto(r.MediaItemId, r.Score))
                .ToListAsync();

            return Ok(ratings);
        }

        // PUT: api/Ratings/{mediaItemId}
        [HttpPut("{mediaItemId}")]
        public async Task<IActionResult> SetRating(Guid mediaItemId, RatingRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var mediaExists = await _context.MediaItems.AnyAsync(m => m.Id == mediaItemId);
            if (!mediaExists) return NotFound();

            var existing = await _context.Ratings
                .FirstOrDefaultAsync(r => r.MediaItemId == mediaItemId && r.ApplicationUserId == userId.Value);

            if (existing != null)
            {
                existing.Score = dto.Score;
            }
            else
            {
                _context.Ratings.Add(new Rating
                {
                    Id = Guid.NewGuid(),
                    MediaItemId = mediaItemId,
                    ApplicationUserId = userId.Value,
                    Score = dto.Score
                });
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/Ratings/{mediaItemId}
        [HttpDelete("{mediaItemId}")]
        public async Task<IActionResult> DeleteRating(Guid mediaItemId)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var rating = await _context.Ratings
                .FirstOrDefaultAsync(r => r.MediaItemId == mediaItemId && r.ApplicationUserId == userId.Value);

            if (rating == null) return NotFound();

            _context.Ratings.Remove(rating);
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
