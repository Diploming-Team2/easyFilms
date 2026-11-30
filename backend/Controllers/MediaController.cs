using backend.DTO.Media;
using backend.Infrastructure;
using backend.Models;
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
                    m.Ratings.Any() ? (int?)m.Ratings.Average(r => r.Score) : null
                ))
                .FirstOrDefaultAsync();
            if (mediaDetails == null)
            {
                return NotFound();
            }
            return Ok(mediaDetails);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutMediaItem(Guid id, MediaItem media)
        {
            if (id != media.Id)
            {
                return BadRequest();
            }

            _context.Entry(media).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MediaItemExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        bool MediaItemExists(Guid id)
        {
            return _context.MediaItems.Any(e => e.Id == id);
        }

        [HttpPost]
        public async Task<ActionResult<MediaItem>> PostMediaItem(CreateMediaDto createMediaDto)
        {
            var mediaItem = new MediaItem
            {
                Id = Guid.NewGuid(),
                Title = createMediaDto.Title,
                Description = createMediaDto.Description,
                Type = Enum.Parse<MediaItem.MediaType>(createMediaDto.Type),
                ReleaseDate = createMediaDto.ReleaseDate,
                PosterUrl = createMediaDto.PosterUrl,
                BackdropUrl = createMediaDto.BackdropUrl,
                HlsPlaylistUrl = createMediaDto.HlsPlaylistUrl
            };

            _context.MediaItems.Add(mediaItem);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetMediaItem", new { id = mediaItem.Id }, mediaItem);
        }

        [HttpDelete("{id}")]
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
    }
}
