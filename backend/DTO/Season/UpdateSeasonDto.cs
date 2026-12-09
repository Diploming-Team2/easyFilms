namespace backend.DTO.Season
{
    public record UpdateSeasonDto
    (
        string? Title,
        string? Description,
        int? SeasonNumber,
        int? EpisodeCount,
        DateTime? ReleaseDate,
        DateTime? FinishedDate
    );
}
