using backend.DTO.Media;

namespace backend.DTO.Actor
{
    public record ActorRequestDto
    (
        string Name,
        string? Bio,
        string? Nationality,
        string? ProfileImageUrl,
        DateOnly? BirthDate,
        List<Guid> MediaItemIds
    );
}
