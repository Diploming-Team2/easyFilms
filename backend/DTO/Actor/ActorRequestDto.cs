using backend.Models;

namespace backend.DTO.Actor
{
    public record ActorRequestDto
    (
        string Name,
        string? ShortBio,
        string? FullBio,
        double? Rating,
        string? Nationality,
        string? ActorImageUrl,
        DateOnly? StartOfCareer,
        DateOnly? EndOfCareer,
        DateOnly? BirthDate,
        List<ActorRole> Roles,
        List<Guid> MediaItemIds
    );
}