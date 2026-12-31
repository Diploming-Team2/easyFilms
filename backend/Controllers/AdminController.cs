using backend.DTO.Actor;
using backend.DTO.Admin;
using backend.DTO.Genre;
using backend.Infrastructure;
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
        private const int MaxBatchVerificationItems = 200;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IValidator<ChangeRoleDto> _changeRoleValidator;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            AppDbContext context,
            IValidator<ChangeRoleDto> changeRoleValidator)
        {
            _userManager = userManager;
            _context = context;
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
                var trimmed = search.Trim();
                var normalizedSearch = trimmed.ToUpperInvariant();
                var pattern = $"%{trimmed}%";

                query = query.Where(u =>
                    (u.NormalizedEmail != null && u.NormalizedEmail.Contains(normalizedSearch)) ||
                    (u.NormalizedUserName != null && u.NormalizedUserName.Contains(normalizedSearch)) ||
                    (u.DisplayName != null && EF.Functions.ILike(u.DisplayName, pattern)));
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

        // GET: api/Admin/media/unverified?search=...&type=Movie&page=1&pageSize=20
        [HttpGet("media/unverified")]
        public async Task<ActionResult<UnverifiedMediaListDto>> GetUnverifiedMedia(
            [FromQuery] string? search = null,
            [FromQuery] string? type = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var baseQuery = _context.MediaItems
                .AsNoTracking()
                .Where(m => !m.IsVerified);

            var countsByTypeRaw = await baseQuery
                .GroupBy(m => m.Type)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            var countsByType = countsByTypeRaw
                .ToDictionary(x => x.Type.ToString(), x => x.Count);

            var filteredQuery = baseQuery;

            if (!string.IsNullOrWhiteSpace(type))
            {
                if (!Enum.TryParse<MediaItem.MediaType>(type.Trim(), ignoreCase: true, out var mediaType))
                {
                    return BadRequest($"Invalid media type '{type}'.");
                }

                filteredQuery = filteredQuery.Where(m => m.Type == mediaType);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                filteredQuery = filteredQuery.Where(m =>
                    EF.Functions.ILike(m.Title, pattern) ||
                    (m.OriginalTitle != null && EF.Functions.ILike(m.OriginalTitle, pattern)) ||
                    (m.ExternalId != null && EF.Functions.ILike(m.ExternalId, pattern)));
            }

            var totalCount = await filteredQuery.CountAsync(ct);

            var mediaItems = await filteredQuery
                .OrderByDescending(m => m.AddedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(m => m.Genres)
                .Include(m => m.Actors)
                .Include(m => m.Seasons)
                    .ThenInclude(s => s.Episodes)
                .AsSplitQuery()
                .ToListAsync(ct);

            var items = mediaItems.Select(MapToUnverifiedDto).ToList();

            return Ok(new UnverifiedMediaListDto(
                Items: items,
                TotalCount: totalCount,
                Page: page,
                PageSize: pageSize,
                CountsByType: countsByType
            ));
        }

        // POST: api/Admin/media/verify
        [HttpPost("media/verify")]
        public async Task<ActionResult<MediaVerificationBatchResultDto>> VerifyMediaBatch(
            [FromBody] MediaVerificationBatchDto dto,
            CancellationToken ct = default)
        {
            if (dto.MediaItemIds is null || dto.MediaItemIds.Count == 0)
            {
                return BadRequest("At least one mediaItemId is required.");
            }

            var distinctIds = dto.MediaItemIds.Distinct().ToList();
            if (distinctIds.Count > MaxBatchVerificationItems)
            {
                return BadRequest($"Cannot process more than {MaxBatchVerificationItems} items per request.");
            }

            var items = await _context.MediaItems
                .Where(m => distinctIds.Contains(m.Id))
                .ToListAsync(ct);

            var foundIds = items.Select(m => m.Id).ToHashSet();
            var notFoundIds = distinctIds.Where(id => !foundIds.Contains(id)).ToList();

            var toVerify = items.Where(m => !m.IsVerified).ToList();
            var alreadyVerifiedCount = items.Count - toVerify.Count;

            foreach (var item in toVerify)
            {
                item.IsVerified = true;
            }

            if (toVerify.Count > 0)
            {
                await _context.SaveChangesAsync(ct);
            }

            return Ok(new MediaVerificationBatchResultDto(
                Message: $"Verified {toVerify.Count} media item(s) (already verified: {alreadyVerifiedCount}, not found: {notFoundIds.Count}).",
                AffectedCount: toVerify.Count,
                AlreadyInTargetStateCount: alreadyVerifiedCount,
                SkippedIds: [],
                NotFoundIds: notFoundIds
            ));
        }

        // PATCH: api/Admin/media/{id}/verify?isVerified=true
        [HttpPatch("media/{id:guid}/verify")]
        public async Task<IActionResult> SetMediaVerification(
            Guid id,
            [FromQuery] bool isVerified = true,
            CancellationToken ct = default)
        {
            var mediaItem = await _context.MediaItems.FindAsync([id], ct);
            if (mediaItem == null)
            {
                return NotFound();
            }

            mediaItem.IsVerified = isVerified;
            await _context.SaveChangesAsync(ct);

            return Ok(new
            {
                id = mediaItem.Id,
                title = mediaItem.Title,
                isVerified = mediaItem.IsVerified
            });
        }

        // POST: api/Admin/media/bulk-delete?onlyUnverified=true
        [HttpPost("media/bulk-delete")]
        public async Task<ActionResult<MediaVerificationBatchResultDto>> BulkDeleteMedia(
            [FromBody] MediaVerificationBatchDto dto,
            [FromQuery] bool onlyUnverified = true,
            CancellationToken ct = default)
        {
            if (dto.MediaItemIds is null || dto.MediaItemIds.Count == 0)
            {
                return BadRequest("At least one mediaItemId is required.");
            }

            var distinctIds = dto.MediaItemIds.Distinct().ToList();
            if (distinctIds.Count > MaxBatchVerificationItems)
            {
                return BadRequest($"Cannot process more than {MaxBatchVerificationItems} items per request.");
            }

            var items = await _context.MediaItems
                .Where(m => distinctIds.Contains(m.Id))
                .ToListAsync(ct);

            var foundIds = items.Select(m => m.Id).ToHashSet();
            var notFoundIds = distinctIds.Where(id => !foundIds.Contains(id)).ToList();

            var skippedIds = onlyUnverified
                ? items.Where(m => m.IsVerified).Select(m => m.Id).ToList()
                : [];

            var toDelete = onlyUnverified
                ? items.Where(m => !m.IsVerified).ToList()
                : items;

            if (toDelete.Count > 0)
            {
                _context.MediaItems.RemoveRange(toDelete);
                await _context.SaveChangesAsync(ct);
            }

            return Ok(new MediaVerificationBatchResultDto(
                Message: $"Deleted {toDelete.Count} media item(s) (skipped verified: {skippedIds.Count}, not found: {notFoundIds.Count}).",
                AffectedCount: toDelete.Count,
                AlreadyInTargetStateCount: 0,
                SkippedIds: skippedIds,
                NotFoundIds: notFoundIds
            ));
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
                UserName = user.UserName,
                DisplayName = user.DisplayName,
                Email = user.Email!,
                Role = user.Privilege.ToString(),
                AddedAt = user.AddedAt,
                IsBlocked = UserBlocking.IsBlocked(user)
            };
        }

        private static UnverifiedMediaItemDto MapToUnverifiedDto(MediaItem m)
        {
            var seasons = m.Seasons
                .OrderBy(s => s.SeasonNumber)
                .Select(s => new UnverifiedSeasonSummaryDto(
                    s.Id,
                    s.SeasonNumber,
                    s.Title,
                    s.EpisodeCount,
                    s.Episodes
                        .OrderBy(e => e.EpisodeNumber)
                        .Select(e => new UnverifiedEpisodeSummaryDto(
                            e.Id,
                            e.EpisodeNumber,
                            e.Title,
                            e.DurationInSeconds,
                            e.HlsPlaylistUrl
                        ))
                        .ToList()
                ))
                .ToList();

            var episodesCount = seasons.Sum(s => s.Episodes.Count);

            return new UnverifiedMediaItemDto(
                Id: m.Id,
                Title: m.Title,
                OriginalTitle: m.OriginalTitle,
                Type: m.Type.ToString(),
                ReleaseDate: m.ReleaseDate,
                AddedDate: m.AddedDate,
                DurationInSeconds: m.DurationInSeconds,
                ShortDescription: m.ShortDescription,
                FullDescription: m.FullDescription,
                PosterUrl: m.PosterUrl,
                BackdropUrl: m.BackdropUrl,
                HlsPlaylistUrl: m.HlsPlaylistUrl,
                ExternalId: m.ExternalId,
                SourceUrl: ResolveSourceUrl(m.ExternalId),
                Screenplay: m.Screenplay,
                AgeRating: m.AgeRating,
                Countries: m.Countries,
                Tags: m.Tags,
                Genres: m.Genres.OrderBy(g => g.Name).Select(g => new GenreDto(g.Id, g.Name, g.Slug)).ToList(),
                Actors: m.Actors.OrderBy(a => a.Name).Select(a => new ActorDto(a.Id, a.Name)).ToList(),
                IsVerified: m.IsVerified,
                HasSeasons: seasons.Count > 0,
                SeasonsCount: seasons.Count,
                EpisodesCount: episodesCount,
                Seasons: seasons
            );
        }

        private static string? ResolveSourceUrl(string? externalId)
        {
            if (string.IsNullOrWhiteSpace(externalId))
                return null;

            var trimmed = externalId.Trim();

            if (trimmed.StartsWith("youtube:", StringComparison.OrdinalIgnoreCase))
                return $"https://www.youtube.com/watch?v={trimmed["youtube:".Length..]}";

            if (trimmed.StartsWith("tmdb-tv:", StringComparison.OrdinalIgnoreCase))
                return $"https://www.themoviedb.org/tv/{trimmed["tmdb-tv:".Length..]}";

            if (trimmed.StartsWith("anilist:", StringComparison.OrdinalIgnoreCase))
                return $"https://anilist.co/anime/{trimmed["anilist:".Length..]}";

            if (trimmed.StartsWith("archive-series:", StringComparison.OrdinalIgnoreCase))
                return $"https://archive.org/details/{trimmed["archive-series:".Length..]}";

            if (trimmed.StartsWith("archive-anime:", StringComparison.OrdinalIgnoreCase))
                return $"https://archive.org/details/{trimmed["archive-anime:".Length..]}";

            return $"https://archive.org/details/{trimmed}";
        }
    }
}
