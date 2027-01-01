namespace backend.DTO.Media
{
    public record MediaCardDto
    (
        Guid Id,
        string Title,
        string? ShortDescription,
        string Type,
        string? PosterUrl,
        string? BackdropUrl,
        DateOnly? ReleaseDate,
        double? Score,
        string? AgeRating,
        List<string> Tags,
        List<string> Genres
    );
}