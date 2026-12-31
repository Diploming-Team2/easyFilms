using backend.DTO.Profile;
using FluentValidation;

namespace backend.Validators
{
    public class DeleteAccountValidator : AbstractValidator<DeleteAccountDto>
    {
        public DeleteAccountValidator()
        {
            RuleFor(x => x.Confirmation)
                .NotEmpty()
                .WithMessage("Confirmation (username or password) is required.")
                .MaximumLength(256);
        }
    }
}

