namespace backend.DTO.WatchHistory
{
    public record WatchHistoryDto
    (
        Guid Id,
        Guid? MediaItemId,
        string? MediaTitle,
        string? PosterUrl,
        Guid? EpisodeId,
        string? EpisodeTitle,
        int? EpisodeNumber,
        int? SeasonNumber,
        int SecondsWatched,
        bool IsFinished,
        DateTime LastWatchedAt
    );

    public record UpsertWatchHistoryDto
    (
        Guid? MediaItemId,
        Guid? EpisodeId,
        int SecondsWatched,
        bool IsFinished
    );
}
