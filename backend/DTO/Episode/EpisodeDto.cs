namespace backend.DTO.Episode
{
    public record EpisodeDto
    (
        Guid Id,
        int EpisodeNumber,
        string Title,
        string? Description,
        int DurationInSeconds,
        string? ThumbnailUrl,
        string HlsPlaylistUrl,
        Guid SeasonId
    );
}
