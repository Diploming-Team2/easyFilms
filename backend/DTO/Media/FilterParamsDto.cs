namespace backend.DTO.Media
{
    public record FilterParamsDto
    (
        string? Title,
        string? Type,
        DateOnly? ReleaseDateFrom,
        DateOnly? ReleaseDateTo,
        int? ScoreFrom,
        int? ScoreTo
    );
}
