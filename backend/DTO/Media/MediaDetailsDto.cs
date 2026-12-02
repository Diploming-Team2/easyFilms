using backend.DTO.Actor;
using backend.DTO.Genre;

namespace backend.DTO.Media
{
    public record MediaDetailsDto
    (
        Guid Id,
        string Title,
        string? Description,
        int DurationInSeconds,
        string Type,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? HlsPlaylistUrl,
        int? Score,
        List<GenreDto> Genres,
        List<ActorDto> Actors
    );
}
