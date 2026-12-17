namespace backend.DTO.Profile;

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

public record UpdateProfileDto
(
    string? UserName,
    string? ProfilePictureUrl
);

public record ChangePasswordDto
(
    string CurrentPassword,
    string NewPassword
);