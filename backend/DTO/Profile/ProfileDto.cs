namespace backend.DTO.Profile;

public record ProfileDto
(
    Guid Id,
    string? UserName,
    string? Email,
    string Role

);

public record UpdateProfileDto
(
    string? UserName

);

public record ChangePasswordDto
(
    string CurrentPassword,
    string NewPassword
);