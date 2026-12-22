namespace backend.DTO.Profile
{
    public record ChangePasswordDto
    (
        string CurrentPassword,
        string NewPassword
    );
}
