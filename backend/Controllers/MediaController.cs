using Azure.Core;
using backend.DTO.Media;
using backend.DTO.Genre;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MediaController : ControllerBase
    {
        private readonly AppDbContext _context;

        public MediaController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Media
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MediaCardDto>>> GetMediaCards()
        {
            var mediaCards = await _context.MediaItems
                .Select(m => new MediaCardDto
                (
                    m.Id,
                    m.Title,
                    m.Type.ToString(),
                    m.PosterUrl,
                    m.ReleaseDate,
                    m.Ratings.Any() ? (int?)m.Ratings.Average(r => r.Score) : null
                ))
                .ToListAsync();
            return Ok(mediaCards);
        }

        // GET: api/Media/card-details/5
        [HttpGet("card-details/{id}")]
        public async Task<ActionResult<MediaCardDto>> GetMediaCard(Guid id)
        {
            var mediaCard = await _context.MediaItems
                .Where(m => m.Id == id)
                .Select(m => new MediaCardDto
                (
                    m.Id,
                    m.Title,
                    m.Type.ToString(),
                    m.PosterUrl,
                    m.ReleaseDate,
                    m.Ratings.Any() ? (int?)m.Ratings.Average(r => r.Score) : null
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
            var mediaDetails = await _context.MediaItems
                .Where(m => m.Id == id)
                .Select(m => new MediaDetailsDto
                (
                    m.Id,
                    m.Title,
                    m.Description,
                    m.DurationInSeconds,
                    m.Type.ToString(),
                    m.ReleaseDate,
                    m.PosterUrl,
                    m.BackdropUrl,
                    m.HlsPlaylistUrl,
                    m.Ratings.Any() ? (int?)m.Ratings.Average(r => r.Score) : null,
                    m.Genres.Select(g => new GenreDto(g.Id, g.Name, g.Slug)).ToList(),
                    m.Actors.Select(a => new ActorListDto(a.Id, a.Name)).ToList()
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

            var genres = await _context.Genres
                .Where(g => updateMediaDto.GenreIds.Contains(g.Id))
                .ToListAsync();

            var actors = await _context.Actors
                .Where(a => updateMediaDto.ActorIds.Contains(a.Id))
                .ToListAsync();

            var mediaItem = await _context.MediaItems.FindAsync(id);
            if (mediaItem == null)
            {
                return NotFound();
            }

            mediaItem.Title = updateMediaDto.Title;
            mediaItem.Description = updateMediaDto.Description;
            mediaItem.Type = mediaType;
            mediaItem.ReleaseDate = updateMediaDto.ReleaseDate;
            mediaItem.PosterUrl = updateMediaDto.PosterUrl;
            mediaItem.BackdropUrl = updateMediaDto.BackdropUrl;
            mediaItem.HlsPlaylistUrl = updateMediaDto.HlsPlaylistUrl;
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
                Title = createMediaDto.Title,
                Description = createMediaDto.Description,
                Type = mediaType,
                ReleaseDate = createMediaDto.ReleaseDate,
                PosterUrl = createMediaDto.PosterUrl,
                BackdropUrl = createMediaDto.BackdropUrl,
                HlsPlaylistUrl = createMediaDto.HlsPlaylistUrl,
                Genres = genres,
                Actors = actors
            };

            _context.MediaItems.Add(mediaItem);
            await _context.SaveChangesAsync();

            var resultDto = new MediaDetailsDto(
                mediaItem.Id,
                mediaItem.Title,
                mediaItem.Description,
                mediaItem.DurationInSeconds,
                mediaItem.Type.ToString(),
                mediaItem.ReleaseDate,
                mediaItem.PosterUrl,
                mediaItem.BackdropUrl,
                mediaItem.HlsPlaylistUrl,
                null, //no ratings yet
                mediaItem.Genres.Select(g => new GenreDto(g.Id, g.Name, g.Slug)).ToList(),
                mediaItem.Actors.Select(a => new ActorListDto(a.Id, a.Name)).ToList()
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

            if(mediaType == MediaItem.MediaType.Series && !string.IsNullOrEmpty(hlsPlaylistUrl))
            {
                return BadRequest("Series cannot have an HLS playlist URL.");
            }

            return null;
        }

        //MAKE SURE TO IMPLEMENT FILTRATION AND (possibly) PAGINATION LATER!!!
    }
}
