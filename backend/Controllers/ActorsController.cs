using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Models;
using backend.Infrastructure;

[Route("api/[controller]")]
[ApiController]
public class ActorsController : ControllerBase
{
    private readonly AppDbContext _context;
    public ActorsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Actor
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Actor>>> GetActor()
    {
        return await _context.Actor.ToListAsync();
    }

    // GET: api/Actor/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Actor>> GetActor(System.Guid id)
    {
        var actor = await _context.Actor.FindAsync(id);

        if (actor == null)
        {
            return NotFound();
        }

        return actor;
    }

    // PUT: api/Actor/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutActor(System.Guid? id, Actor actor)
    {
        if (id != actor.Id)
        {
            return BadRequest();
        }

        _context.Entry(actor).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!ActorExists(id))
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

    // POST: api/Actor
    [HttpPost]
    public async Task<ActionResult<Actor>> PostActor(Actor actor)
    {
        _context.Actor.Add(actor);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetActor", new { id = actor.Id }, actor);
    }

    // DELETE: api/Actor/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteActor(System.Guid? id)
    {
        var actor = await _context.Actor.FindAsync(id);
        if (actor == null)
        {
            return NotFound();
        }

        _context.Actor.Remove(actor);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool ActorExists(System.Guid? id)
    {
        return _context.Actor.Any(e => e.Id == id);
    }
}
