namespace backend.DTO.Rating
{
    public record RatingDto
    (
        Guid MediaItemId,
        int? Score
    );
}