using backend.DTO.Auth;
using backend.Infrastructure;
using backend.Models;
using backend.Services;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly JwtTokenService _tokenService;
        private readonly SesEmailService _emailService;
        private readonly GoogleAuthService _googleAuthService;
        private readonly IValidator<RegisterDto> _registerValidator;
        private readonly IValidator<LoginDto> _loginValidator;
        private readonly IValidator<ForgotPasswordDto> _forgotPasswordValidator;
        private readonly IValidator<ResetPasswordDto> _resetPasswordValidator;
        private readonly IValidator<GoogleLoginDto> _googleLoginValidator;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            JwtTokenService tokenService,
            SesEmailService emailService,
            GoogleAuthService googleAuthService,
            IValidator<RegisterDto> registerValidator,
            IValidator<LoginDto> loginValidator,
            IValidator<ForgotPasswordDto> forgotPasswordValidator,
            IValidator<ResetPasswordDto> resetPasswordValidator,
            IValidator<GoogleLoginDto> googleLoginValidator)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _emailService = emailService;
            _googleAuthService = googleAuthService;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
            _forgotPasswordValidator = forgotPasswordValidator;
            _resetPasswordValidator = resetPasswordValidator;
            _googleLoginValidator = googleLoginValidator;
        }

        [EnableRateLimiting("auth")]
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
        {
            dto.Email = dto.Email.Trim();

            var validation = await _registerValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                return ValidationFailed(validation);
            }

            if (await _userManager.FindByEmailAsync(dto.Email) != null)
            {
                ModelState.AddModelError(nameof(dto.Email), "Email is already taken.");
                return ValidationProblem(ModelState);
            }

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                Privilege = ApplicationUser.UserPrivilege.User
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            await _emailService.SendEmailConfirmationAsync(user.Email!, confirmationToken);

            if (!result.Succeeded)
            {
                return IdentityFailed(result);
            }

            return Ok(_tokenService.CreateAuthResponse(user));
        }

        [EnableRateLimiting("auth")]
        [HttpPost("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailDto dto)
        {
            var email = dto.Email.Trim();
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                ModelState.AddModelError("InvalidToken", "Invalid confirmation request.");
                return ValidationProblem(ModelState);
            }

            var result = await _userManager.ConfirmEmailAsync(user, dto.Token);
            if (!result.Succeeded)
            {
                return IdentityFailed(result);
            }

            return Ok();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
        {
            dto.Email = dto.Email.Trim();

            var validation = await _loginValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                return ValidationFailed(validation);
            }

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                return Unauthorized();
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
            if (result.IsLockedOut && UserBlocking.IsBlocked(user))
            {
                return Problem("Account is blocked.", statusCode: StatusCodes.Status403Forbidden);
            }
            if (result.IsLockedOut)
            {
                return Problem("Too many failed attempts. Try again later.", statusCode: StatusCodes.Status429TooManyRequests);
            }
            if (!result.Succeeded)
            {
                return Unauthorized();
            }

            return Ok(_tokenService.CreateAuthResponse(user, dto.RememberMe));
        }

        [EnableRateLimiting("auth")]
        [HttpPost("google")]
        public async Task<ActionResult<AuthResponseDto>> GoogleLogin(GoogleLoginDto dto)
        {
            var validation = await _googleLoginValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                return ValidationFailed(validation);
            }

            var payload = await _googleAuthService.GetUserFromCodeAsync(dto.Code);
            if (payload == null)
            {
                return Unauthorized();
            }

            var user = await _userManager.FindByEmailAsync(payload.Email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = payload.Email,
                    DisplayName = string.IsNullOrWhiteSpace(payload.Name) ? null : payload.Name.Trim(),
                    Email = payload.Email,
                    EmailConfirmed = true,
                    Privilege = ApplicationUser.UserPrivilege.User
                };

                var result = await _userManager.CreateAsync(user);
                if (!result.Succeeded)
                {
                    return IdentityFailed(result);
                }
            }

            if (UserBlocking.IsBlocked(user))
            {
                return Problem("Account is blocked.", statusCode: StatusCodes.Status403Forbidden);
            }

            return Ok(_tokenService.CreateAuthResponse(user, dto.RememberMe));
        }

        [EnableRateLimiting("auth")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            dto.Email = dto.Email.Trim();

            var validation = await _forgotPasswordValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                return ValidationFailed(validation);
            }

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                await _emailService.SendPasswordResetEmailAsync(user.Email!, token);
            }

            return Ok();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            dto.Email = dto.Email.Trim();

            var validation = await _resetPasswordValidator.ValidateAsync(dto);
            if (!validation.IsValid)
            {
                return ValidationFailed(validation);
            }

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                ModelState.AddModelError("InvalidToken", "Invalid token.");
                return ValidationProblem(ModelState);
            }

            var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
            if (!result.Succeeded)
            {
                return IdentityFailed(result);
            }

            return Ok();
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<UserDto>> Me()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            return new UserDto
            {
                Id = user.Id,
                UserName = user.UserName,
                DisplayName = user.DisplayName,
                Email = user.Email!,
                Role = user.Privilege.ToString()
            };
        }

        private ActionResult ValidationFailed(ValidationResult validation)
        {
            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return ValidationProblem(ModelState);
        }

        private ActionResult IdentityFailed(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }
            return ValidationProblem(ModelState);
        }
    }
}
