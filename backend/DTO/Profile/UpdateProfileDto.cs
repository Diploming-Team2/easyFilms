namespace backend.DTO.Profile
{
    public record UpdateProfileDto
    (
        string? DisplayName,
        string? UserName,
        string? ProfilePictureUrl
    );
}
