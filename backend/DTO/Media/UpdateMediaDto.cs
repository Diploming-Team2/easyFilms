namespace backend.DTO.Media
{
    public record UpdateMediaDto
    (
        string Title,
        string? Description,
        string Type,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? HlsPlaylistUrl
    );
}
