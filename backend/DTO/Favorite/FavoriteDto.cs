namespace backend.DTO.Favorite
{
    public record FavoriteDto
    (
        Guid MediaItemId,
        string Title,
        string? PosterUrl,
        DateTime AddedAt
    );
}
