namespace backend.DTO.Profile
{
    public record ProfileDto
    (
        Guid Id,
        string? UserName,
        string? DisplayName,
        string? Email,
        bool EmailConfirmed,
        string? ProfilePictureUrl,
        DateTime AddedAt,
        string Privilege,
        bool HasPassword
    );
}