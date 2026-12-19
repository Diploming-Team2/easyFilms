using backend.DTO.Media;

namespace backend.DTO.Actor
{
    public record ActorDetailsDto
    (
        Guid Id,
        string Name,
        string? Bio,
        string? Nationality,
        string? ProfileImageUrl,
        DateOnly? StartOfCareer,
        DateOnly? EndOfCareer,
        DateOnly? BirthDate,
        List<MediaDto> MediaItems
    );
}
