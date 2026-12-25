namespace backend.DTO.WatchHistory
{
    public record WatchHistoryDto
    (
        Guid Id,
        Guid? MediaItemId,
        string? MediaTitle,
        string? PosterUrl,
        string? BackdropUrl,
        int DurationSeconds,
        Guid? EpisodeId,
        string? EpisodeTitle,
        int? EpisodeNumber,
        int? SeasonNumber,
        int SecondsWatched,
        bool IsFinished,
        DateTime LastWatchedAt
    );
}
