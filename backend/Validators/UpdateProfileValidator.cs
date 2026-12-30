using backend.DTO.Profile;
using FluentValidation;

namespace backend.Validators
{
    public class UpdateProfileValidator : AbstractValidator<UpdateProfileDto>
    {
        public UpdateProfileValidator()
        {
            RuleFor(x => x.DisplayName)
                .MaximumLength(100)
                .When(x => x.DisplayName is not null);

            RuleFor(x => x.UserName)
                .Must(v => !string.IsNullOrWhiteSpace(v?.Trim().TrimStart('@')))
                .WithMessage("Username cannot be empty.")
                .Must(v => v!.Trim().TrimStart('@').Length >= 3)
                .WithMessage("Username must be at least 3 characters long.")
                .MaximumLength(256)
                .When(x => x.UserName is not null);

            RuleFor(x => x.ProfilePictureUrl)
                .MaximumLength(1000)
                .When(x => !string.IsNullOrWhiteSpace(x.ProfilePictureUrl));
        }
    }
}
