using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Models;
using backend.Infrastructure;

[Route("api/[controller]")]
[ApiController]
public class WatchHistoryController : ControllerBase
{
    private readonly AppDbContext _context;
    public WatchHistoryController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/UserWatchHistory
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserWatchHistory>>> GetUserWatchHistory()
    {
        return await _context.UserWatchHistories.ToListAsync();
    }

    // GET: api/UserWatchHistory/5
    [HttpGet("{id}")]
    public async Task<ActionResult<UserWatchHistory>> GetUserWatchHistory(System.Guid id)
    {
        var userwatchhistory = await _context.UserWatchHistories.FindAsync(id);

        if (userwatchhistory == null)
        {
            return NotFound();
        }

        return userwatchhistory;
    }

    // PUT: api/UserWatchHistory/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutUserWatchHistory(System.Guid? id, UserWatchHistory userwatchhistory)
    {
        if (id != userwatchhistory.Id)
        {
            return BadRequest();
        }

        _context.Entry(userwatchhistory).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!UserWatchHistoryExists(id))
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

    // POST: api/UserWatchHistory
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<UserWatchHistory>> PostUserWatchHistory(UserWatchHistory userwatchhistory)
    {
        _context.UserWatchHistories.Add(userwatchhistory);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetUserWatchHistory", new { id = userwatchhistory.Id }, userwatchhistory);
    }

    // DELETE: api/UserWatchHistory/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUserWatchHistory(System.Guid? id)
    {
        var userwatchhistory = await _context.UserWatchHistories.FindAsync(id);
        if (userwatchhistory == null)
        {
            return NotFound();
        }

        _context.UserWatchHistories.Remove(userwatchhistory);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool UserWatchHistoryExists(System.Guid? id)
    {
        return _context.UserWatchHistories.Any(e => e.Id == id);
    }
}
