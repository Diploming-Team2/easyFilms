using backend.DTO.Actor;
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
    public class ActorsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ActorsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Actor
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ActorCardDto>>> GetActor()
        {
            var actors = await _context.Actors
                .OrderBy(a => a.Name)
                .Select(a => new ActorCardDto
                (
                    a.Id,
                    a.Name,
                    a.Nationality,
                    a.ProfileImageUrl
                ))
                .ToListAsync();
            return Ok(actors);
        }

        // GET: api/Actor/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ActorDetailsDto>> GetActorDetails(Guid id)
        {
            var actor = await _context.Actors
                .Where(a => a.Id == id)
                .Select(a => new ActorDetailsDto
                (
                    a.Id,
                    a.Name,
                    a.Bio,
                    a.Nationality,
                    a.ProfileImageUrl,
                    a.StartOfCareer,
                    a.EndOfCareer,
                    a.BirthDate,
                    a.MediaItems.Select(m => new MediaDto(m.Id, m.Title)).ToList()
                ))
                .FirstOrDefaultAsync();
            if (actor == null)
            {
                return NotFound();
            }
            return Ok(actor);
        }

        // PUT: api/Actor/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutActor(Guid id, ActorRequestDto updateActorDto)
        {
            var actor = await _context.Actors
                .Include(a => a.MediaItems)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (actor == null)
            {
                return NotFound();
            }

            var mediaItems = await _context.MediaItems
                .Where(m => updateActorDto.MediaItemIds.Contains(m.Id))
                .ToListAsync();


            actor.Name = updateActorDto.Name;
            actor.Bio = updateActorDto.Bio;
            actor.Nationality = updateActorDto.Nationality;
            actor.ProfileImageUrl = updateActorDto.ProfileImageUrl;
            actor.StartOfCareer = updateActorDto.StartOfCareer;
            actor.EndOfCareer = updateActorDto.EndOfCareer;
            actor.BirthDate = updateActorDto.BirthDate;
            actor.MediaItems = mediaItems;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Actor
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ActorDetailsDto>> PostActor(ActorRequestDto createActorDto)
        {
            var mediaItems = await _context.MediaItems
                .Where(m => createActorDto.MediaItemIds.Contains(m.Id))
                .ToListAsync();

            var actor = new Actor
            {
                Id = Guid.NewGuid(),
                Name = createActorDto.Name,
                Bio = createActorDto.Bio,
                Nationality = createActorDto.Nationality,
                ProfileImageUrl = createActorDto.ProfileImageUrl,
                StartOfCareer = createActorDto.StartOfCareer,
                EndOfCareer = createActorDto.EndOfCareer,
                BirthDate = createActorDto.BirthDate,
                MediaItems = mediaItems
            };

            _context.Actors.Add(actor);
            await _context.SaveChangesAsync();

            var resultDto = new ActorDetailsDto(
                actor.Id,
                actor.Name,
                actor.Bio,
                actor.Nationality,
                actor.ProfileImageUrl,
                actor.StartOfCareer,
                actor.EndOfCareer,
                actor.BirthDate,
                actor.MediaItems.Select(m => new MediaDto(m.Id, m.Title)).ToList()
            );

            return CreatedAtAction(nameof(GetActorDetails), new { id = actor.Id }, resultDto);
        }

        // DELETE: api/Actor/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteActor(Guid id)
        {
            var actor = await _context.Actors.FindAsync(id);
            if (actor == null)
            {
                return NotFound();
            }

            _context.Actors.Remove(actor);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}