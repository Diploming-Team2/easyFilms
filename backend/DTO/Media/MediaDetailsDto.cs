using backend.DTO.Actor;
using backend.DTO.Genre;

namespace backend.DTO.Media
{
    public record MediaDetailsDto
    (
        Guid Id,
        string Title,
        string? OriginalTitle,
        string? FullDescription,
        int DurationInSeconds,
        string Type,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? HlsPlaylistUrl,
        string? Screenplay,
        string? AgeRating,
        List<string> Countries,
        List<string> Tags,
        double? Score,
        List<GenreDto> Genres,
        List<ActorDto> Actors,
        bool HasSeasons
    );
}
