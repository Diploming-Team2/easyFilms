namespace backend.DTO.Actor
{
    public record ActorCardDto
    (
        Guid Id,
        string Name,
        string? Nationality,
        string? ProfileImageUrl
    );
}
