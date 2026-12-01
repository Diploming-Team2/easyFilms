namespace backend.DTO.Actor
{
    public record UpdateActorDto
    (
        string? Name,
        DateOnly? BirthDate,
        string? Nationality
    );
}
