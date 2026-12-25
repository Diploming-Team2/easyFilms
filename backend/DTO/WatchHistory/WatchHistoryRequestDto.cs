namespace backend.DTO.WatchHistory
{
    public record WatchHistoryRequestDto
    (
        Guid? MediaItemId,
        Guid? EpisodeId,
        int SecondsWatched,
        bool IsFinished
    );
}
