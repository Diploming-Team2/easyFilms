namespace backend.DTO.Media
{
    public record FilterParamsDto
    (
        string? Title = null,
        string? Type = null,
        DateOnly? ReleaseDateFrom = null,
        DateOnly? ReleaseDateTo = null,
        double? ScoreFrom = null,
        double? ScoreTo = null,
        List<Guid>? GenreIds = null,
        string? Country = null,
        string? AgeRating = null,
        string? Tag = null,
        bool? IsVerified = null,
        string? SortBy = null,
        int Page = 1,
        int PageSize = 20
    );
}