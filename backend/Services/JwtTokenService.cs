using System.Security.Claims;
using System.Text;
using backend.DTO.Auth;
using backend.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace backend.Services
{
    public class JwtTokenService
    {
        private readonly IConfiguration _configuration;

        public JwtTokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public AuthResponseDto CreateAuthResponse(ApplicationUser user, bool rememberMe = false)
        {
            var jwt = _configuration.GetSection("Jwt");
            var expiresAt = rememberMe
                ? DateTime.UtcNow.AddDays(jwt.GetValue<int>("RememberMeDays"))
                : DateTime.UtcNow.AddMinutes(jwt.GetValue<int>("ExpiresMinutes"));
            var role = user.Privilege.ToString();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email!),
                new Claim(ClaimTypes.Role, role),
                new Claim(JwtUserValidator.SecurityStampClaim, user.SecurityStamp ?? string.Empty)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = jwt["Issuer"],
                Audience = jwt["Audience"],
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            };

            var token = new JsonWebTokenHandler().CreateToken(tokenDescriptor);

            return new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = new UserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    DisplayName = user.DisplayName,
                    Email = user.Email!,
                    Role = role
                }
            };
        }
    }
}
