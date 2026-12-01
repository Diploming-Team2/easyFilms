namespace backend.DTO.Episode
{
    public record CreateEpisodeDto
    (
        string Title,
        int EpisodeNumber, //maybe remove in favor of automatic numbering based on existing episodes in the same season
        int SeasonNumber,
        DateOnly ReleaseDate,
        Guid MediaId
    );
}
