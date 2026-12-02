using backend.DTO.Genres;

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
        List<ActorListDto> Actors
    );
}
