using backend.DTO.Admin;
using FluentValidation;

namespace backend.Validators
{
    public class ChangeRoleValidator : AbstractValidator<ChangeRoleDto>
    {
        public ChangeRoleValidator()
        {
            RuleFor(x => x.Role)
                .NotEmpty()
                .Must(role => role == "User" || role == "Admin")
                .WithMessage("Role must be 'User' or 'Admin'.");
        }
    }
}
