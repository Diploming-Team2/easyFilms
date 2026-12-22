namespace backend.DTO.Profile
{
    public record UpdateProfileDto
    (
        //string? DisplayName, //implement later
        string? UserName,
        string? ProfilePictureUrl
    );
}
