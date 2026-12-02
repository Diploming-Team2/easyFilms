using backend.Models;

namespace backend.Services
{
    public static class UserBlocking
    {
        public static readonly DateTimeOffset BlockedUntil = new DateTimeOffset(9999, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public static bool IsBlocked(ApplicationUser user)
        {
            return user.LockoutEnd >= BlockedUntil;
        }
    }
}
