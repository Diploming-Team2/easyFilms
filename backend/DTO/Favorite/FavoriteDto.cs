namespace backend.DTO.Favorite
{
    public record FavoriteDto
    (
        Guid MediaItemId,
        string Title,
        string? PosterUrl,
        DateOnly? ReleaseDate,
        double? Score,
        List<string> Genres,
        DateTime AddedAt
    );
}
