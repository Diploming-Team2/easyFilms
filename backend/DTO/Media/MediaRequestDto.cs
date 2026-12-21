namespace backend.DTO.Media
{
    public record MediaRequestDto
    (
        string Title,
        string? OriginalTitle,
        string? ShortDescription,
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
        List<Guid> GenreIds,
        List<Guid> ActorIds
    );
}
