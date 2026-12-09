using backend.DTO.Episode;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/[controller]")]
[ApiController]
public class EpisodesController : ControllerBase
{
    private readonly AppDbContext _context;

    public EpisodesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Episodes
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EpisodeDto>>> GetEpisodes([FromQuery] Guid? seasonId)
    {
        var query = _context.Episodes.AsQueryable();

        if (seasonId.HasValue)
        {
            query = query.Where(e => e.SeasonId == seasonId.Value);
        }

        var episodes = await query
            .OrderBy(e => e.EpisodeNumber)
            .Select(e => new EpisodeDto
            (
                e.Id,
                e.EpisodeNumber,
                e.Title,
                e.Description,
                e.DurationInSeconds,
                e.ThumbnailUrl,
                e.HlsPlaylistUrl,
                e.SeasonId
            ))
            .ToListAsync();

        return Ok(episodes);
    }

    // GET: api/Episodes/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<EpisodeDto>> GetEpisode(Guid id)
    {
        var episode = await _context.Episodes
            .Where(e => e.Id == id)
            .Select(e => new EpisodeDto
            (
                e.Id,
                e.EpisodeNumber,
                e.Title,
                e.Description,
                e.DurationInSeconds,
                e.ThumbnailUrl,
                e.HlsPlaylistUrl,
                e.SeasonId
            ))
            .FirstOrDefaultAsync();

        if (episode == null)
        {
            return NotFound();
        }

        return Ok(episode);
    }

    // POST: api/Episodes
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<EpisodeDto>> PostEpisode(CreateEpisodeDto dto)
    {
        var seasonExists = await _context.Seasons.AnyAsync(s => s.Id == dto.SeasonId);
        if (!seasonExists)
        {
            return BadRequest($"Season with ID '{dto.SeasonId}' does not exist.");
        }

        var episodeExists = await _context.Episodes.AnyAsync(e =>
            e.SeasonId == dto.SeasonId && e.EpisodeNumber == dto.EpisodeNumber);
        if (episodeExists)
        {
            return Conflict($"Episode {dto.EpisodeNumber} already exists in this season.");
        }

        var episode = new Episode
        {
            Id = Guid.NewGuid(),
            EpisodeNumber = dto.EpisodeNumber,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            DurationInSeconds = dto.DurationInSeconds,
            ThumbnailUrl = dto.ThumbnailUrl?.Trim(),
            HlsPlaylistUrl = dto.HlsPlaylistUrl.Trim(),
            SeasonId = dto.SeasonId
        };

        _context.Episodes.Add(episode);
        await _context.SaveChangesAsync();

        var resultDto = new EpisodeDto
        (
            episode.Id,
            episode.EpisodeNumber,
            episode.Title,
            episode.Description,
            episode.DurationInSeconds,
            episode.ThumbnailUrl,
            episode.HlsPlaylistUrl,
            episode.SeasonId
        );

        return CreatedAtAction(nameof(GetEpisode), new { id = episode.Id }, resultDto);
    }

    // PUT: api/Episodes/{id}
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PutEpisode(Guid id, UpdateEpisodeDto dto)
    {
        var episode = await _context.Episodes.FindAsync(id);
        if (episode == null)
        {
            return NotFound();
        }

        if (dto.EpisodeNumber.HasValue && dto.EpisodeNumber.Value != episode.EpisodeNumber)
        {
            var duplicateExists = await _context.Episodes.AnyAsync(e =>
                e.SeasonId == episode.SeasonId &&
                e.EpisodeNumber == dto.EpisodeNumber.Value &&
                e.Id != id);

            if (duplicateExists)
            {
                return Conflict($"Episode {dto.EpisodeNumber.Value} already exists in this season.");
            }

            episode.EpisodeNumber = dto.EpisodeNumber.Value;
        }

        if (dto.Title != null)
        {
            episode.Title = dto.Title.Trim();
        }

        if (dto.Description != null)
        {
            episode.Description = dto.Description.Trim();
        }

        if (dto.DurationInSeconds.HasValue)
        {
            episode.DurationInSeconds = dto.DurationInSeconds.Value;
        }

        if (dto.ThumbnailUrl != null)
        {
            episode.ThumbnailUrl = dto.ThumbnailUrl.Trim();
        }

        if (dto.HlsPlaylistUrl != null)
        {
            episode.HlsPlaylistUrl = dto.HlsPlaylistUrl.Trim();
        }

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/Episodes/{id}
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteEpisode(Guid id)
    {
        var episode = await _context.Episodes.FindAsync(id);
        if (episode == null)
        {
            return NotFound();
        }

        _context.Episodes.Remove(episode);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}