namespace backend.DTO.Season
{
    public record CreateSeasonDto
    (
        string Title,
        string? Description,
        int SeasonNumber,
        int? EpisodeCount,
        DateTime? ReleaseDate,
        DateTime? FinishedDate,
        Guid MediaItemId
    );
}
