using backend.DTO.Auth;
using FluentValidation;

namespace backend.Validators
{
    public class GoogleLoginValidator : AbstractValidator<GoogleLoginDto>
    {
        public GoogleLoginValidator()
        {
            RuleFor(x => x.Code)
                .NotEmpty();
        }
    }
}
