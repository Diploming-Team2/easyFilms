namespace backend.DTO.Converters
{
    public record ImportSingleSeriesRequest(
        string ArchiveIdentifier,
        int? TmdbTvId = null,
        int DefaultSeasonNumber = 1,
        string? MediaTypeOverride = null,
        bool MarkAsVerified = true
    );
}

