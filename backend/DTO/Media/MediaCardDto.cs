namespace backend.DTO.Media
{
    public record MediaCardDto
    (
        Guid Id,
        string Title,
        string Type,
        string? PosterUrl,
        DateOnly? ReleaseDate,
        int? Score
    );
}
