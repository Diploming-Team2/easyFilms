using System.Security.Claims;
using backend.DTO.Profile;
using backend.Models;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IValidator<UpdateProfileDto> _updateProfileValidator;
        private readonly IValidator<DeleteAccountDto> _deleteAccountValidator;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            IValidator<UpdateProfileDto> updateProfileValidator,
            IValidator<DeleteAccountDto> deleteAccountValidator)
        {
            _userManager = userManager;
            _updateProfileValidator = updateProfileValidator;
            _deleteAccountValidator = deleteAccountValidator;
        }

        // GET: api/Profile
        [HttpGet]
        public async Task<ActionResult<ProfileDto>> GetProfile()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            return Ok(await MapToProfileDtoAsync(user));
        }

        // PUT: api/Profile
        [HttpPut]
        public async Task<ActionResult<ProfileDto>> UpdateProfile(UpdateProfileDto dto)
        {
            var validation = await _updateProfileValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
                return ValidationProblem(ModelState);
            }

            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            // DisplayName is non-unique; an empty/whitespace string clears it so UI falls back to UserName.
            if (dto.DisplayName != null)
            {
                user.DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName)
                    ? null
                    : dto.DisplayName.Trim();
            }

            // UserName remains unique (enforced by ASP.NET Core Identity via UpdateAsync without rotating SecurityStamp).
            if (dto.UserName != null)
            {
                var normalizedUserName = dto.UserName.Trim().TrimStart('@');
                if (!string.IsNullOrWhiteSpace(normalizedUserName))
                {
                    user.UserName = normalizedUserName;
                }
            }

            if (dto.ProfilePictureUrl != null)
            {
                user.ProfilePictureUrl = string.IsNullOrWhiteSpace(dto.ProfilePictureUrl)
                    ? null
                    : dto.ProfilePictureUrl.Trim();
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors.Select(e => e.Description));
            }

            return Ok(await MapToProfileDtoAsync(user));
        }

        // PUT: api/Profile/password
        // for changing the password when logged in, not for resetting it when forgotten
        [HttpPut("password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors.Select(e => e.Description));
            }

            return NoContent();
        }

        // DELETE: api/Profile
        [HttpDelete]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountDto dto)
        {
            var validation = await _deleteAccountValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
                return ValidationProblem(ModelState);
            }

            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return Unauthorized();
            }

            if (user.Privilege == ApplicationUser.UserPrivilege.Admin)
            {
                var adminCount = await _userManager.Users
                    .CountAsync(u => u.Privilege == ApplicationUser.UserPrivilege.Admin);
                if (adminCount <= 1)
                {
                    return BadRequest(new { message = "Cannot delete the last remaining admin account." });
                }
            }

            var hasPassword = await _userManager.HasPasswordAsync(user);
            var passwordMatches = hasPassword && await _userManager.CheckPasswordAsync(user, dto.Confirmation);

            var trimmedConfirmation = dto.Confirmation.Trim();
            var withoutLeadingAt = trimmedConfirmation.TrimStart('@');
            var userNameMatches = !string.IsNullOrEmpty(user.UserName) &&
                (trimmedConfirmation.Equals(user.UserName, StringComparison.OrdinalIgnoreCase) ||
                 withoutLeadingAt.Equals(user.UserName, StringComparison.OrdinalIgnoreCase));

            if (!passwordMatches && !userNameMatches)
            {
                return BadRequest(new { message = "Confirmation failed. Enter your username or current password." });
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors.Select(e => e.Description));
            }

            return NoContent();
        }

        private async Task<ApplicationUser?> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _userManager.FindByIdAsync(userId);
        }

        private async Task<ProfileDto> MapToProfileDtoAsync(ApplicationUser user)
        {
            var hasPassword = await _userManager.HasPasswordAsync(user);
            return new ProfileDto
            (
                user.Id,
                user.UserName,
                user.DisplayName,
                user.Email,
                user.EmailConfirmed,
                user.ProfilePictureUrl,
                user.AddedAt,
                user.Privilege.ToString(),
                hasPassword
            );
        }
    }
}