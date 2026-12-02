using backend.DTO.Genre;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GenresController : ControllerBase
    {
        private readonly AppDbContext _context;

        public GenresController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Genre
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GenreDto>>> GetGenre()
        {
            var genres = await _context.Genres
                .OrderBy(g => g.Name)
                .Select(g => new GenreDto
                (
                    g.Id,
                    g.Name,
                    g.Slug
                ))
                .ToListAsync();
            return Ok(genres);
        }

        // GET: api/Genre/5
        [HttpGet("{id}")]
        public async Task<ActionResult<GenreDto>> GetGenre(Guid id)
        {
            var genre = await _context.Genres
                .Where(g => g.Id == id)
                .Select(g => new GenreDto
                (
                    g.Id,
                    g.Name,
                    g.Slug
                ))
                .FirstOrDefaultAsync();

            if (genre == null)
            {
                return NotFound();
            }
            return Ok(genre);
        }

        // PUT: api/Genre/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutGenre(Guid id, GenreRequestDto updateGenreDto)
        {
            var genre = await _context.Genres.FindAsync(id);
            if (genre == null)
            {
                return NotFound();
            }

            var slug = updateGenreDto.Slug.ToLowerInvariant().Trim();
            if(await _context.Genres.AnyAsync(g => g.Slug == slug && g.Id != id))
            {
                return BadRequest($"Genre with slug '{slug}' already exists.");
            }
            genre.Name = updateGenreDto.Name;
            genre.Slug = slug;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Genre
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<GenreDto>> PostGenre(GenreRequestDto createGenreDto)
        {
            var slug = createGenreDto.Slug.ToLowerInvariant().Trim();
            if (await _context.Genres.AnyAsync(g => g.Slug == slug))
            {
                return BadRequest($"Genre with slug '{slug}' already exists.");
            }

            var genre = new Genre
            {
                Id = Guid.NewGuid(),
                //Name = dto.Name.Trim(), //think about adding trimming everywhere
                Name = createGenreDto.Name,
                Slug = slug,
            };

            _context.Genres.Add(genre);
            await _context.SaveChangesAsync();

            var resultDto = new GenreDto(
                genre.Id,
                genre.Name,
                genre.Slug
            );

            return CreatedAtAction(nameof(GetGenre), new { id = genre.Id }, resultDto);
        }

        // DELETE: api/Genre/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteGenre(Guid id)
        {
            var genre = await _context.Genres.FindAsync(id);
            if (genre == null)
            {
                return NotFound();
            }

            _context.Genres.Remove(genre);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}