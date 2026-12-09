namespace backend.DTO.Episode
{
    public record CreateEpisodeDto
    (
        int EpisodeNumber,
        string Title,
        string? Description,
        int DurationInSeconds,
        string? ThumbnailUrl,
        string HlsPlaylistUrl,
        Guid SeasonId
    );
}
