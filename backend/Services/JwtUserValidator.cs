using System.Security.Claims;
using backend.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;

namespace backend.Services
{
    public static class JwtUserValidator
    {
        public const string SecurityStampClaim = "security_stamp";

        public static async Task ValidateAsync(TokenValidatedContext context)
        {
            var principal = context.Principal!;
            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = userId == null ? null : await userManager.FindByIdAsync(userId);

            if (user == null
                || user.SecurityStamp != principal.FindFirstValue(SecurityStampClaim)
                || user.Privilege.ToString() != principal.FindFirstValue(ClaimTypes.Role)
                || UserBlocking.IsBlocked(user))
            {
                context.Fail("Token is no longer valid.");
            }
        }
    }
}
