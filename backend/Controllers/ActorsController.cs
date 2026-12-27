using backend.DTO.Actor;
using backend.DTO.Media;
using backend.Infrastructure;
using backend.Models;
using backend.Services;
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
        private readonly ActorEnrichmentService _actorEnrichmentService;

        public ActorsController(
            AppDbContext context,
            ActorEnrichmentService actorEnrichmentService)
        {
            _context = context;
            _actorEnrichmentService = actorEnrichmentService;
        }

        // GET: api/Actors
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
                    a.ActorImageUrl
                ))
                .ToListAsync();

            return Ok(actors);
        }

        // GET: api/Actors/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ActorDetailsDto>> GetActorDetails(Guid id, CancellationToken ct)
        {
            await _actorEnrichmentService.TryEnsureEnrichedAsync(id, ct);

            var actor = await _context.Actors
                .Where(a => a.Id == id)
                .Select(a => new ActorDetailsDto
                (
                    a.Id,
                    a.Name,
                    a.ShortBio,
                    a.FullBio,
                    a.Rating,
                    a.Nationality,
                    a.ActorImageUrl,
                    a.StartOfCareer,
                    a.EndOfCareer,
                    a.BirthDate,
                    a.Roles,
                    a.MediaItems.Select(m => new MediaDto(m.Id, m.Title)).ToList()
                ))
                .FirstOrDefaultAsync(ct);

            if (actor == null)
            {
                return NotFound();
            }

            return Ok(actor);
        }

        // PUT: api/Actors/5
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
            actor.ShortBio = updateActorDto.ShortBio;
            actor.FullBio = updateActorDto.FullBio;
            actor.Rating = updateActorDto.Rating;
            actor.Nationality = updateActorDto.Nationality;
            actor.ActorImageUrl = updateActorDto.ActorImageUrl;
            actor.StartOfCareer = updateActorDto.StartOfCareer;
            actor.EndOfCareer = updateActorDto.EndOfCareer;
            actor.BirthDate = updateActorDto.BirthDate;
            actor.Roles = updateActorDto.Roles.Distinct().ToList();
            actor.MediaItems = mediaItems;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Actors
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
                ShortBio = createActorDto.ShortBio,
                FullBio = createActorDto.FullBio,
                Rating = createActorDto.Rating,
                Nationality = createActorDto.Nationality,
                ActorImageUrl = createActorDto.ActorImageUrl,
                StartOfCareer = createActorDto.StartOfCareer,
                EndOfCareer = createActorDto.EndOfCareer,
                BirthDate = createActorDto.BirthDate,
                Roles = createActorDto.Roles.Distinct().ToList(),
                MediaItems = mediaItems
            };

            _context.Actors.Add(actor);
            await _context.SaveChangesAsync();

            var resultDto = new ActorDetailsDto(
                actor.Id,
                actor.Name,
                actor.ShortBio,
                actor.FullBio,
                actor.Rating,
                actor.Nationality,
                actor.ActorImageUrl,
                actor.StartOfCareer,
                actor.EndOfCareer,
                actor.BirthDate,
                actor.Roles,
                actor.MediaItems.Select(m => new MediaDto(m.Id, m.Title)).ToList()
            );

            return CreatedAtAction(nameof(GetActorDetails), new { id = actor.Id }, resultDto);
        }

        // DELETE: api/Actors/5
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