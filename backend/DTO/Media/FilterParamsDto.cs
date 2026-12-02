namespace backend.DTO.Media
{
    public record FilterParamsDto //UNFINISHED!!!
    (
        string? Title,
        string? Type,
        DateOnly? ReleaseDateFrom,
        DateOnly? ReleaseDateTo,
        int? ScoreFrom,
        int? ScoreTo
    );
}
