using System.Security.Claims;
using backend.DTO.Review;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReviewsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Reviews/media/{mediaItemId}
        [HttpGet("media/{mediaItemId}")]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsForMedia(Guid mediaItemId)
        {
            var mediaExists = await _context.MediaItems.AnyAsync(m => m.Id == mediaItemId);
            if (!mediaExists)
            {
                return NotFound($"MediaItem with ID '{mediaItemId}' does not exist.");
            }

            var reviews = await _context.Reviews
                .Where(r => r.MediaItemId == mediaItemId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewDto
                (
                    r.Id,
                    r.MediaItemId,
                    r.UserId,
                    r.User.UserName,
                    r.User.DisplayName,
                    r.User.ProfilePictureUrl,
                    r.Text,
                    r.CreatedAt
                ))
                .ToListAsync();

            return Ok(reviews);
        }

        // POST: api/Reviews/media/{mediaItemId}
        [HttpPost("media/{mediaItemId}")]
        [Authorize]
        public async Task<ActionResult<ReviewDto>> CreateReview(Guid mediaItemId, ReviewRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var text = dto.Text.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return BadRequest("Review text cannot be empty.");
            }

            var mediaExists = await _context.MediaItems.AnyAsync(m => m.Id == mediaItemId);
            if (!mediaExists)
            {
                return NotFound($"MediaItem with ID '{mediaItemId}' does not exist.");
            }

            var review = new Review
            {
                Id = Guid.NewGuid(),
                UserId = userId.Value,
                MediaItemId = mediaItemId,
                Text = text,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            var user = await _context.Users
                .Where(u => u.Id == userId.Value)
                .Select(u => new { u.UserName, u.DisplayName, u.ProfilePictureUrl })
                .FirstOrDefaultAsync();

            var resultDto = new ReviewDto
            (
                review.Id,
                review.MediaItemId,
                review.UserId,
                user?.UserName,
                user?.DisplayName,
                user?.ProfilePictureUrl,
                review.Text,
                review.CreatedAt
            );

            return StatusCode(StatusCodes.Status201Created, resultDto);
        }

        // PUT: api/Reviews/{id}
        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateReview(Guid id, ReviewRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var text = dto.Text.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return BadRequest("Review text cannot be empty.");
            }

            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }

            if (review.UserId != userId.Value)
            {
                return Forbid();
            }

            review.Text = text;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Reviews/{id}
        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteReview(Guid id)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }

            var isAdmin = User.IsInRole("Admin");
            if (review.UserId != userId.Value && !isAdmin)
            {
                return Forbid();
            }

            _context.Reviews.Remove(review);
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