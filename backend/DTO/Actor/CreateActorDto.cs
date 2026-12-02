namespace backend.DTO.Actor
{
    public record CreateActorDto
    (
        string Name,
        string? Bio,
        string? Nationality,
        string? ProfileImageUrl,
        DateOnly? BirthDate,
        ICollection<Guid>? MediaItemIds
    );
}
