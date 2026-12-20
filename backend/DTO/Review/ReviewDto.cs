namespace backend.DTO.Review
{
    public record ReviewDto
    (
        Guid Id,
        Guid MediaItemId,
        Guid UserId,
        string? UserName,
        string? UserProfilePictureUrl,
        string Text,
        DateTime CreatedAt
    );
}
