using backend.DTO.ActorSubscription;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ActorSubscriptionsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ActorSubscriptionsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/ActorSubscriptions
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ActorSubscriptionDto>>> GetActorSubscriptions()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var rawSubscriptions = await _context.UserActorSubscriptions
                .Where(s => s.UserId == userId.Value)
                .OrderByDescending(s => s.SubscribedAt)
                .Select(s => new
                {
                    s.ActorId,
                    s.Actor.Name,
                    s.Actor.ActorImageUrl,
                    s.Actor.Roles,
                    s.SubscribedAt
                })
                .ToListAsync();

            var subscriptions = rawSubscriptions
                .Select(s => new ActorSubscriptionDto
                (
                    s.ActorId,
                    s.Name,
                    s.ActorImageUrl,
                    s.Roles.Select(r => r.ToString()).ToList(),
                    s.SubscribedAt
                ))
                .ToList();

            return Ok(subscriptions);
        }

        // POST: api/ActorSubscriptions/{actorId}
        [HttpPost("{actorId}")]
        public async Task<IActionResult> AddActorSubscription(Guid actorId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var actorExists = await _context.Actors.AnyAsync(a => a.Id == actorId);
            if (!actorExists)
            {
                return NotFound($"Actor with ID '{actorId}' does not exist.");
            }

            var alreadyExists = await _context.UserActorSubscriptions.AnyAsync(s =>
                s.UserId == userId.Value && s.ActorId == actorId);

            if (alreadyExists)
            {
                return NoContent();
            }

            var subscription = new UserActorSubscription
            {
                UserId = userId.Value,
                ActorId = actorId,
                SubscribedAt = DateTime.UtcNow
            };

            _context.UserActorSubscriptions.Add(subscription);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/ActorSubscriptions/{actorId}
        [HttpDelete("{actorId}")]
        public async Task<IActionResult> RemoveActorSubscription(Guid actorId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized();
            }

            var subscription = await _context.UserActorSubscriptions
                .FirstOrDefaultAsync(f => f.UserId == userId.Value && f.ActorId == actorId);

            if (subscription == null)
            {
                return NotFound();
            }

            _context.UserActorSubscriptions.Remove(subscription);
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
