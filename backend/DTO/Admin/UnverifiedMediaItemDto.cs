using backend.DTO.Actor;
using backend.DTO.Genre;

namespace backend.DTO.Admin
{
    public record UnverifiedEpisodeSummaryDto
    (
        Guid Id,
        int EpisodeNumber,
        string Title,
        int DurationInSeconds,
        string HlsPlaylistUrl
    );

    public record UnverifiedSeasonSummaryDto
    (
        Guid Id,
        int SeasonNumber,
        string Title,
        int? EpisodeCount,
        List<UnverifiedEpisodeSummaryDto> Episodes
    );

    public record UnverifiedMediaItemDto
    (
        Guid Id,
        string Title,
        string? OriginalTitle,
        string Type,
        DateOnly? ReleaseDate,
        DateTime AddedDate,
        int DurationInSeconds,
        string? ShortDescription,
        string? FullDescription,
        string? PosterUrl,
        string? BackdropUrl,
        string? HlsPlaylistUrl,
        string? ExternalId,
        string? SourceUrl,
        string? Screenplay,
        string? AgeRating,
        List<string> Countries,
        List<string> Tags,
        List<GenreDto> Genres,
        List<ActorDto> Actors,
        bool IsVerified,
        bool HasSeasons,
        int SeasonsCount,
        int EpisodesCount,
        List<UnverifiedSeasonSummaryDto> Seasons
    );

    public record UnverifiedMediaListDto
    (
        List<UnverifiedMediaItemDto> Items,
        int TotalCount,
        int Page,
        int PageSize,
        Dictionary<string, int> CountsByType
    );
}

