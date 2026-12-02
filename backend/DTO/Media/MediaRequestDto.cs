namespace backend.DTO.Media
{
    public record MediaRequestDto
    (
        string Title,
        string? Description,
        string Type,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? HlsPlaylistUrl,
        List<Guid> GenreIds,
        List<Guid> ActorIds
    );
}
