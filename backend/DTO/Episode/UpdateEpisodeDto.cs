namespace backend.DTO.Episode
{
    public record UpdateEpisodeDto
    (
        int? EpisodeNumber,
        string? Title,
        string? Description,
        int? DurationInSeconds,
        string? ThumbnailUrl,
        string? HlsPlaylistUrl
    );
}
