using backend.DTO.Subscription;
using backend.Models;
using backend.Services;
using FluentValidation;

namespace backend.Validators
{
    public class PurchaseSubscriptionValidator : AbstractValidator<PurchaseSubscriptionDto>
    {
        public PurchaseSubscriptionValidator()
        {
            RuleFor(x => x.Plan)
                .NotEmpty()
                .IsEnumName(typeof(Subscription.SubscriptionPlan), caseSensitive: false);

            RuleFor(x => x.PeriodMonths)
                .Must(SubscriptionPricing.IsValidPeriod)
                .WithMessage("Period must be 1, 3 or 12 months.");
        }
    }
}
