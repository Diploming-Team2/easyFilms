using backend.DTO.Actor;
using backend.DTO.Genre;
using backend.DTO.Media;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MediaController : ControllerBase
    {
        private readonly AppDbContext _context;

        public MediaController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Media?title=...&type=Movie&genreIds=...&page=1&pageSize=20
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MediaCardDto>>> GetMediaCards([FromQuery] FilterParamsDto filter)
        {
            var query = _context.MediaItems.AsQueryable();

            if (User.IsInRole("Admin") && filter.IsVerified.HasValue)
            {
                query = query.Where(m => m.IsVerified == filter.IsVerified.Value);
            }
            else
            {
                query = query.Where(m => m.IsVerified);
            }

            if (!string.IsNullOrWhiteSpace(filter.Title))
            {
                var pattern = $"%{filter.Title.Trim()}%";
                query = query.Where(m =>
                    EF.Functions.ILike(m.Title, pattern) ||
                    (m.OriginalTitle != null && EF.Functions.ILike(m.OriginalTitle, pattern)) ||
                    (m.ShortDescription != null && EF.Functions.ILike(m.ShortDescription, pattern)));
            }

            if (!string.IsNullOrWhiteSpace(filter.Type))
            {
                if (!Enum.TryParse<MediaItem.MediaType>(filter.Type, ignoreCase: true, out var mediaType))
                {
                    return BadRequest($"Invalid media type '{filter.Type}'.");
                }
                query = query.Where(m => m.Type == mediaType);
            }

            if (filter.ReleaseDateFrom.HasValue)
            {
                query = query.Where(m => m.ReleaseDate >= filter.ReleaseDateFrom.Value);
            }

            if (filter.ReleaseDateTo.HasValue)
            {
                query = query.Where(m => m.ReleaseDate <= filter.ReleaseDateTo.Value);
            }

            if (filter.ScoreFrom.HasValue)
            {
                query = query.Where(m => m.Ratings.Any() && m.Ratings.Average(r => r.Score) >= filter.ScoreFrom.Value);
            }

            if (filter.ScoreTo.HasValue)
            {
                query = query.Where(m => m.Ratings.Any() && m.Ratings.Average(r => r.Score) <= filter.ScoreTo.Value);
            }

            if (filter.GenreIds != null && filter.GenreIds.Count > 0)
            {
                query = query.Where(m => m.Genres.Any(g => filter.GenreIds.Contains(g.Id)));
            }

            if (!string.IsNullOrWhiteSpace(filter.Country))
            {
                var country = filter.Country.Trim();
                query = query.Where(m => m.Countries.Contains(country));
            }

            if (!string.IsNullOrWhiteSpace(filter.AgeRating))
            {
                var ageRating = filter.AgeRating.Trim();
                query = query.Where(m => m.AgeRating == ageRating);
            }

            if (!string.IsNullOrWhiteSpace(filter.Tag))
            {
                var tag = filter.Tag.Trim();
                query = query.Where(m => m.Tags.Contains(tag));
            }

            var page = Math.Max(1, filter.Page);
            var pageSize = Math.Clamp(filter.PageSize, 1, 100);

            var sortByScore = string.Equals(filter.SortBy, "score", StringComparison.OrdinalIgnoreCase);

            var mediaCards = await query
                .OrderByDescending(m => sortByScore ? m.Ratings.Average(r => r.Score) ?? 0 : 0)
                .ThenByDescending(m => m.ReleaseDate.HasValue)
                .ThenByDescending(m => m.ReleaseDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new MediaCardDto
                (
                     m.Id,
                     m.Title,
                     m.ShortDescription,
                     m.Type.ToString(),
                     m.PosterUrl,
                     m.BackdropUrl,
                     m.ReleaseDate,
                     m.Ratings.Any(r => r.Score != null) ? (double?)Math.Round(m.Ratings.Average(r => r.Score)!.Value, 1) : null,
                     m.AgeRating,
                     m.Tags,
                     m.Genres.Select(g => g.Name).ToList()
                ))
                .ToListAsync();

            return Ok(mediaCards);
        }

        // GET: api/Media/card-details/5
        //uneeded, think about deleting
        [HttpGet("card-details/{id}")]
        public async Task<ActionResult<MediaCardDto>> GetMediaCard(Guid id)
        {
            var isAdmin = User.IsInRole("Admin");

            var mediaCard = await _context.MediaItems
                .Where(m => m.Id == id && (isAdmin || m.IsVerified))
                .Select(m => new MediaCardDto
                (
                    m.Id,
                    m.Title,
                    m.ShortDescription,
                    m.Type.ToString(),
                    m.PosterUrl,
                    m.BackdropUrl,
                    m.ReleaseDate,
                    m.Ratings.Any(r => r.Score != null) ? (double?)Math.Round(m.Ratings.Average(r => r.Score)!.Value, 1) : null,
                    m.AgeRating,
                    m.Tags,
                    m.Genres.Select(g => g.Name).ToList()
                ))
                .FirstOrDefaultAsync();

            if (mediaCard == null)
            {
                return NotFound();
            }

            return Ok(mediaCard);
        }

        // GET: api/Media/5
        [HttpGet("{id}")]
        public async Task<ActionResult<MediaDetailsDto>> GetMediaDetails(Guid id)
        {
            var isAdmin = User.IsInRole("Admin");

            var mediaDetails = await _context.MediaItems
                .Where(m => m.Id == id && (isAdmin || m.IsVerified))
                .Select(m => new MediaDetailsDto
                (
                    m.Id,
                    m.Title,
                    m.OriginalTitle,
                    m.FullDescription,
                    m.DurationInSeconds,
                    m.Type.ToString(),
                    m.ReleaseDate,
                    m.PosterUrl,
                    m.BackdropUrl,
                    m.HlsPlaylistUrl,
                    m.Screenplay,
                    m.AgeRating,
                    m.Countries,
                    m.Tags,
                    m.Ratings.Any(r => r.Score != null) ? (double?)Math.Round(m.Ratings.Average(r => r.Score)!.Value, 1) : null,
                    m.Genres.Select(g => new GenreDto(g.Id, g.Name, g.Slug)).ToList(),
                    m.Actors.Select(a => new ActorDto(a.Id, a.Name)).ToList(),
                    m.Seasons.Any()
                ))
                .FirstOrDefaultAsync();

            if (mediaDetails == null)
            {
                return NotFound();
            }

            return Ok(mediaDetails);
        }

        // PUT: api/Media/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutMediaItem(Guid id, MediaRequestDto updateMediaDto)
        {
            var validationError = ValidateMedia(updateMediaDto.Type, updateMediaDto.HlsPlaylistUrl, out var mediaType);
            if (validationError != null)
            {
                return validationError;
            }

            var mediaItem = await _context.MediaItems
                .Include(m => m.Genres)
                .Include(m => m.Actors)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (mediaItem == null)
            {
                return NotFound();
            }

            var hasSeasons = await _context.Seasons.AnyAsync(s => s.MediaItemId == id);
            if (hasSeasons)
            {
                if (!string.IsNullOrEmpty(updateMediaDto.HlsPlaylistUrl))
                {
                    return BadRequest("Cannot set a direct video URL on a media item that already has seasons.");
                }

                var allowsSeasons = mediaType is MediaItem.MediaType.Series
                    or MediaItem.MediaType.Cartoon
                    or MediaItem.MediaType.Anime;

                if (!allowsSeasons)
                {
                    return BadRequest("Cannot change type to a non-episodic media type while seasons exist.");
                }
            }

            var genres = await _context.Genres
                .Where(g => updateMediaDto.GenreIds.Contains(g.Id))
                .ToListAsync();

            var actors = await _context.Actors
                .Where(a => updateMediaDto.ActorIds.Contains(a.Id))
                .ToListAsync();

            mediaItem.Title = updateMediaDto.Title.Trim();
            mediaItem.OriginalTitle = updateMediaDto.OriginalTitle?.Trim();
            mediaItem.ShortDescription = updateMediaDto.ShortDescription?.Trim();
            mediaItem.FullDescription = updateMediaDto.FullDescription?.Trim();
            mediaItem.DurationInSeconds = updateMediaDto.DurationInSeconds;
            mediaItem.Type = mediaType;
            mediaItem.ReleaseDate = updateMediaDto.ReleaseDate;
            mediaItem.PosterUrl = updateMediaDto.PosterUrl;
            mediaItem.BackdropUrl = updateMediaDto.BackdropUrl;
            mediaItem.HlsPlaylistUrl = updateMediaDto.HlsPlaylistUrl;
            mediaItem.Screenplay = updateMediaDto.Screenplay?.Trim();
            mediaItem.AgeRating = updateMediaDto.AgeRating?.Trim();
            mediaItem.Countries = CleanList(updateMediaDto.Countries);
            mediaItem.Tags = CleanList(updateMediaDto.Tags);
            mediaItem.Genres = genres;
            mediaItem.Actors = actors;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Media
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<MediaDetailsDto>> PostMediaItem(MediaRequestDto createMediaDto)
        {
            var validationError = ValidateMedia(createMediaDto.Type, createMediaDto.HlsPlaylistUrl, out var mediaType);
            if (validationError != null)
            {
                return validationError;
            }

            var genres = await _context.Genres
                .Where(g => createMediaDto.GenreIds.Contains(g.Id))
                .ToListAsync();

            var actors = await _context.Actors
                .Where(a => createMediaDto.ActorIds.Contains(a.Id))
                .ToListAsync();

            var mediaItem = new MediaItem
            {
                Id = Guid.NewGuid(),
                Title = createMediaDto.Title.Trim(),
                OriginalTitle = createMediaDto.OriginalTitle?.Trim(),
                ShortDescription = createMediaDto.ShortDescription?.Trim(),
                FullDescription = createMediaDto.FullDescription?.Trim(),
                DurationInSeconds = createMediaDto.DurationInSeconds,
                Type = mediaType,
                ReleaseDate = createMediaDto.ReleaseDate,
                PosterUrl = createMediaDto.PosterUrl,
                BackdropUrl = createMediaDto.BackdropUrl,
                HlsPlaylistUrl = createMediaDto.HlsPlaylistUrl,
                Screenplay = createMediaDto.Screenplay?.Trim(),
                AgeRating = createMediaDto.AgeRating?.Trim(),
                Countries = CleanList(createMediaDto.Countries),
                Tags = CleanList(createMediaDto.Tags),
                IsVerified = true,
                Genres = genres,
                Actors = actors
            };

            _context.MediaItems.Add(mediaItem);
            await _context.SaveChangesAsync();

            var resultDto = new MediaDetailsDto(
                mediaItem.Id,
                mediaItem.Title,
                mediaItem.OriginalTitle,
                mediaItem.FullDescription,
                mediaItem.DurationInSeconds,
                mediaItem.Type.ToString(),
                mediaItem.ReleaseDate,
                mediaItem.PosterUrl,
                mediaItem.BackdropUrl,
                mediaItem.HlsPlaylistUrl,
                mediaItem.Screenplay,
                mediaItem.AgeRating,
                mediaItem.Countries,
                mediaItem.Tags,
                null,
                mediaItem.Genres.Select(g => new GenreDto(g.Id, g.Name, g.Slug)).ToList(),
                mediaItem.Actors.Select(a => new ActorDto(a.Id, a.Name)).ToList(),
                false
            );

            return CreatedAtAction(nameof(GetMediaDetails), new { id = mediaItem.Id }, resultDto);
        }

        // DELETE: api/Media/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMediaItem(Guid id)
        {
            var mediaItem = await _context.MediaItems.FindAsync(id);
            if (mediaItem == null)
            {
                return NotFound();
            }

            _context.MediaItems.Remove(mediaItem);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private ActionResult? ValidateMedia(string type, string? hlsPlaylistUrl, out MediaItem.MediaType mediaType)
        {
            if (!Enum.TryParse(type, ignoreCase: true, out mediaType))
            {
                return BadRequest($"Invalid media type {type}.");
            }

            if (mediaType == MediaItem.MediaType.Series && !string.IsNullOrEmpty(hlsPlaylistUrl))
            {
                return BadRequest("Series cannot have an HLS playlist URL.");
            }

            return null;
        }

        private static List<string> CleanList(IEnumerable<string>? items) =>
            items?
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList() ?? new List<string>();
    }
}