namespace backend.DTO.Profile
{
    public record ProfileDto
    (
        Guid Id,
        string? UserName,
        string? Email,
        bool EmailConfirmed,
        string? ProfilePictureUrl,
        DateTime AddedAt,
        string Privilege
    );
}