namespace backend.DTO.Season
{
    public record SeasonDto
    (
        Guid Id,
        string Title,
        string? Description,
        int SeasonNumber,
        int? EpisodeCount,
        DateTime? ReleaseDate,
        DateTime? FinishedDate,
        Guid MediaItemId
    );
}
