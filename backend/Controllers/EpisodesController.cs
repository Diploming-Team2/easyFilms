using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Models;
using backend.Infrastructure;

[Route("api/[controller]")]
[ApiController]
public class EpisodesController : ControllerBase
{
    private readonly AppDbContext _context;
    public EpisodesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Episode
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Episode>>> GetEpisode()
    {
        return await _context.Episodes.ToListAsync();
    }

    // GET: api/Episode/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Episode>> GetEpisode(System.Guid id)
    {
        var episode = await _context.Episodes.FindAsync(id);

        if (episode == null)
        {
            return NotFound();
        }

        return episode;
    }

    // PUT: api/Episode/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutEpisode(System.Guid? id, Episode episode)
    {
        if (id != episode.Id)
        {
            return BadRequest();
        }

        _context.Entry(episode).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!EpisodeExists(id))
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

    // POST: api/Episode
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Episode>> PostEpisode(Episode episode)
    {
        _context.Episodes.Add(episode);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetEpisode", new { id = episode.Id }, episode);
    }

    // DELETE: api/Episode/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEpisode(System.Guid? id)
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

    private bool EpisodeExists(System.Guid? id)
    {
        return _context.Episodes.Any(e => e.Id == id);
    }
}
