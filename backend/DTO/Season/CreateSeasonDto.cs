namespace backend.DTO.Season
{
    public record CreateSeasonDto
        (
        int SeasonNumber,
        string Title,
        string? Description
    );
}
