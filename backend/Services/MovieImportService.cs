using backend.Infrastructure;
using backend.Models;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.RegularExpressions;

namespace backend.Services
{
    public record ImportSummary(int Added, int Skipped, int Failed);

    public class MovieImportService
    {
        private readonly ArchiveOrgService _archiveService;
        private readonly TmdbService _tmdbService;
        private readonly AppDbContext _context;
        private readonly ILogger<MovieImportService> _logger;

        public MovieImportService(
            ArchiveOrgService archiveService,
            TmdbService tmdbService,
            AppDbContext context,
            ILogger<MovieImportService> logger)
        {
            _archiveService = archiveService;
            _tmdbService = tmdbService;
            _context = context;
            _logger = logger;
        }

        public async Task<ImportSummary> ImportMoviesAsync(int count = 20, int page = 1)
        {
            var docs = await _archiveService.SearchFeatureFilmsAsync(count, page);
            int added = 0, skipped = 0, failed = 0;

            foreach (var doc in docs)
            {
                try
                {
                    //1. check if we already have that film using ExternalId
                    var exists = await _context.MediaItems
                        .AnyAsync(m => m.ExternalId == doc.Identifier);

                    if (exists)
                    {
                        skipped++;
                        continue;
                    }

                    //2. get .mp4 from archive.org
                    var archiveMovie = await _archiveService.GetMovieDetailsAsync(doc.Identifier);
                    if (archiveMovie is null)
                    {
                        skipped++;
                        continue;
                    }

                    //3. search in TMDB (backup is archive.org)
                    TmdbMovieResult? tmdb = null;
                    try
                    {
                        tmdb = await _tmdbService.FindMovieDetailsAsync(
                            archiveMovie.Title,
                            archiveMovie.ReleaseYear
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "TMDB lookup failed for {Title}", archiveMovie.Title);
                    }

                    var fullDesc = tmdb?.Overview ?? archiveMovie.Description;
                    var shortDesc = tmdb?.Tagline ?? Truncate(fullDesc, 200);

                    DateOnly? releaseDate = tmdb?.ReleaseDate
                        ?? (archiveMovie.ReleaseYear is >= 1888 and <= 2100
                            ? new DateOnly(archiveMovie.ReleaseYear.Value, 1, 1)
                            : null);

                    var mediaItem = new MediaItem
                    {
                        Id = Guid.NewGuid(),
                        ExternalId = archiveMovie.Identifier,
                        IsVerified = false,
                        Type = MediaItem.MediaType.Movie,
                        Title = tmdb?.Title ?? archiveMovie.Title,
                        OriginalTitle = tmdb?.OriginalTitle ?? archiveMovie.Title,
                        ShortDescription = shortDesc,
                        FullDescription = fullDesc,
                        DurationInSeconds = tmdb?.DurationInSeconds ?? archiveMovie.DurationSeconds ?? 0,
                        ReleaseDate = releaseDate,
                        AddedDate = DateTime.UtcNow,
                        PosterUrl = tmdb?.PosterUrl ?? archiveMovie.FallbackPosterUrl,
                        BackdropUrl = tmdb?.BackdropUrl ?? archiveMovie.FallbackPosterUrl,
                        HlsPlaylistUrl = archiveMovie.VideoUrl,
                        Screenplay = tmdb?.Screenplay,
                        AgeRating = tmdb?.AgeRating,
                        Countries = tmdb?.Countries ?? [],
                        Tags = tmdb?.Tags ?? []
                    };

                    //4. linking genres (taking into account the unique Name and Slug indexes)
                    if (tmdb is not null)
                    {
                        foreach (var rawGenre in tmdb.Genres)
                        {
                            var genre = await GetOrCreateGenreAsync(rawGenre);
                            if (genre is not null && !mediaItem.Genres.Contains(genre))
                                mediaItem.Genres.Add(genre);
                        }

                        //5. linking actors/directors/producers
                        var groupedPeople = tmdb.People.GroupBy(p => p.TmdbId);
                        foreach (var group in groupedPeople)
                        {
                            var first = group.First();
                            var roles = group.Select(p => p.Role).Distinct().ToList();

                            var actor = await GetOrCreateActorAsync(first.TmdbId, first.Name, first.ImageUrl, roles);
                            if (!mediaItem.Actors.Contains(actor))
                                mediaItem.Actors.Add(actor);
                        }
                    }

                    _context.MediaItems.Add(mediaItem);
                    await _context.SaveChangesAsync();
                    added++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to import archive item {Identifier}", doc.Identifier);
                    //clear the ChangeTracker after an error so that a corrupted thing doesn't block next films
                    _context.ChangeTracker.Clear();
                    failed++;
                }
            }

            return new ImportSummary(added, skipped, failed);
        }

        private async Task<Genre?> GetOrCreateGenreAsync(string rawName)
        {
            var name = Capitalize(rawName.Trim());
            var slug = ToSlug(name);
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(slug)) return null;

            var existing = await _context.Genres
                .FirstOrDefaultAsync(g => g.Slug == slug || g.Name.ToLower() == name.ToLower());

            if (existing is not null) return existing;

            var genre = new Genre
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = slug
            };

            _context.Genres.Add(genre);
            return genre;
        }

        private async Task<Actor> GetOrCreateActorAsync(
            int tmdbId, string rawName, string? imageUrl, List<ActorRole> roles)
        {
            var externalId = $"tmdb:{tmdbId}";
            var safeName = Truncate(rawName.Trim(), 300);

            var existing = await _context.Actors
                .FirstOrDefaultAsync(a => a.ExternalId == externalId);

            if (existing is not null)
            {
                foreach (var role in roles)
                {
                    if (!existing.Roles.Contains(role))
                        existing.Roles.Add(role);
                }
                return existing;
            }

            var actor = new Actor
            {
                Id = Guid.NewGuid(),
                ExternalId = externalId,
                Name = safeName,
                ActorImageUrl = imageUrl,
                Roles = roles
            };

            _context.Actors.Add(actor);
            return actor;
        }

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var clean = value.Trim();
            return clean.Length <= maxLength ? clean : clean[..(maxLength - 3)] + "...";
        }

        private static string Capitalize(string value) =>
            string.IsNullOrEmpty(value) ? value : char.ToUpper(value[0]) + value[1..];

        //transliteration for ukrainian genres TMDB ("Наукова фантастика" -> "naukova-fantastyka")
        private static string ToSlug(string text)
        {
            var map = new Dictionary<char, string>
            {
                ['а'] = "a",
                ['б'] = "b",
                ['в'] = "v",
                ['г'] = "h",
                ['ґ'] = "g",
                ['д'] = "d",
                ['е'] = "e",
                ['є'] = "ye",
                ['ж'] = "zh",
                ['з'] = "z",
                ['и'] = "y",
                ['і'] = "i",
                ['ї'] = "yi",
                ['й'] = "y",
                ['к'] = "k",
                ['л'] = "l",
                ['м'] = "m",
                ['н'] = "n",
                ['о'] = "o",
                ['п'] = "p",
                ['р'] = "r",
                ['с'] = "s",
                ['т'] = "t",
                ['у'] = "u",
                ['ф'] = "f",
                ['х'] = "kh",
                ['ц'] = "ts",
                ['ч'] = "ch",
                ['ш'] = "sh",
                ['щ'] = "shch",
                ['ь'] = "",
                ['ю'] = "yu",
                ['я'] = "ya",
                ['\''] = "",
                ['’'] = ""
            };

            var sb = new StringBuilder();
            foreach (var ch in text.ToLowerInvariant())
            {
                if (map.TryGetValue(ch, out var latin))
                    sb.Append(latin);
                else if (char.IsLetterOrDigit(ch))
                    sb.Append(ch);
                else
                    sb.Append('-');
            }

            return Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
        }
    }
}
