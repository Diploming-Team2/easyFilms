namespace backend.DTO.Converters
{
    public record ImportSingleMovieRequest(
        string ArchiveIdentifier,
        int? TmdbId = null,
        bool MarkAsVerified = true
    );
}
