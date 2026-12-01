namespace backend.DTO.Episode
{
    public record UpdateEpisodeDto
    (
        string? Title,
        int? EpisodeNumber, //think about removing
        int? SeasonNumber,
        DateOnly? ReleaseDate
    );
}
