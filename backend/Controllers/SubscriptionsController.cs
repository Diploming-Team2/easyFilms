using System.Security.Claims;
using backend.DTO.Subscription;
using backend.Infrastructure;
using backend.Models;
using backend.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SubscriptionsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IValidator<PurchaseSubscriptionDto> _purchaseValidator;

        public SubscriptionsController(AppDbContext context, IValidator<PurchaseSubscriptionDto> purchaseValidator)
        {
            _context = context;
            _purchaseValidator = purchaseValidator;
        }

        [HttpGet("my")]
        public async Task<ActionResult<SubscriptionDto>> GetMySubscription()
        {
            var subscription = await FindActiveAsync();
            return subscription == null ? NoContent() : Ok(ToDto(subscription));
        }

        [HttpPost]
        public async Task<ActionResult<SubscriptionDto>> Purchase(PurchaseSubscriptionDto dto)
        {
            var validation = await _purchaseValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
                return ValidationProblem(ModelState);
            }

            var userId = GetUserId();
            var plan = Enum.Parse<Subscription.SubscriptionPlan>(dto.Plan, ignoreCase: true);
            var now = DateTime.UtcNow;

            var subscription = await _context.Subscriptions.FindAsync(userId);
            if (subscription == null)
            {
                subscription = new Subscription { UserId = userId };
                _context.Subscriptions.Add(subscription);
            }

            var isRenewal = subscription.Plan == plan && subscription.ExpiresAt > now;
            if (!isRenewal)
            {
                subscription.StartedAt = now;
            }

            subscription.ExpiresAt = (isRenewal ? subscription.ExpiresAt : now).AddMonths(dto.PeriodMonths);
            subscription.Plan = plan;
            subscription.PeriodMonths = dto.PeriodMonths;
            subscription.Price = SubscriptionPricing.GetTotal(plan, dto.PeriodMonths);
            subscription.IsCancelled = false;
            await _context.SaveChangesAsync();

            return Ok(ToDto(subscription));
        }

        [HttpPost("my/cancel")]
        public async Task<ActionResult<SubscriptionDto>> Cancel()
        {
            var subscription = await FindActiveAsync();
            if (subscription == null)
            {
                return NotFound();
            }

            subscription.IsCancelled = true;
            await _context.SaveChangesAsync();

            return Ok(ToDto(subscription));
        }

        private Task<Subscription?> FindActiveAsync()
        {
            var userId = GetUserId();
            return _context.Subscriptions
                .FirstOrDefaultAsync(s => s.UserId == userId && s.ExpiresAt > DateTime.UtcNow);
        }

        private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private static SubscriptionDto ToDto(Subscription subscription) => new(
            subscription.Plan.ToString(),
            subscription.PeriodMonths,
            subscription.Price,
            subscription.StartedAt,
            subscription.ExpiresAt,
            subscription.IsCancelled);
    }
}
