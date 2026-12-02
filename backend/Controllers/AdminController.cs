using backend.DTO.Admin;
using backend.Models;
using backend.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IValidator<ChangeRoleDto> _changeRoleValidator;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            IValidator<ChangeRoleDto> changeRoleValidator)
        {
            _userManager = userManager;
            _changeRoleValidator = changeRoleValidator;
        }

        [HttpGet("users")]
        public async Task<ActionResult<UserListDto>> GetUsers(string? search, int page = 1, int pageSize = 20)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _userManager.Users;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var normalizedSearch = search.Trim().ToUpperInvariant();
                query = query.Where(u => u.NormalizedEmail!.Contains(normalizedSearch));
            }

            var totalCount = await query.CountAsync();

            var users = await query
                .OrderByDescending(u => u.AddedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new UserListDto
            {
                Items = users.Select(ToDto).ToList(),
                TotalCount = totalCount
            };
        }

        [HttpGet("users/{id}")]
        public async Task<ActionResult<AdminUserDto>> GetUser(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            return ToDto(user);
        }

        [HttpPut("users/{id}/role")]
        public async Task<ActionResult<AdminUserDto>> ChangeRole(Guid id, ChangeRoleDto dto)
        {
            var validation = await _changeRoleValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
                return ValidationProblem(ModelState);
            }

            if (IsCurrentUser(id))
            {
                return Problem("You cannot change your own role.", statusCode: StatusCodes.Status400BadRequest);
            }

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            user.Privilege = Enum.Parse<ApplicationUser.UserPrivilege>(dto.Role);
            await _userManager.UpdateAsync(user);

            return ToDto(user);
        }

        [HttpPost("users/{id}/block")]
        public async Task<ActionResult<AdminUserDto>> BlockUser(Guid id)
        {
            if (IsCurrentUser(id))
            {
                return Problem("You cannot block yourself.", statusCode: StatusCodes.Status400BadRequest);
            }

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, UserBlocking.BlockedUntil);

            return ToDto(user);
        }

        [HttpPost("users/{id}/unblock")]
        public async Task<ActionResult<AdminUserDto>> UnblockUser(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);

            return ToDto(user);
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            if (IsCurrentUser(id))
            {
                return Problem("You cannot delete yourself.", statusCode: StatusCodes.Status400BadRequest);
            }

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            await _userManager.DeleteAsync(user);

            return NoContent();
        }

        private bool IsCurrentUser(Guid id)
        {
            return _userManager.GetUserId(User) == id.ToString();
        }

        private static AdminUserDto ToDto(ApplicationUser user)
        {
            return new AdminUserDto
            {
                Id = user.Id,
                Email = user.Email!,
                Role = user.Privilege.ToString(),
                AddedAt = user.AddedAt,
                IsBlocked = UserBlocking.IsBlocked(user)
            };
        }
    }
}
