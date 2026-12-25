using System.ComponentModel.DataAnnotations;

namespace backend.DTO.Rating
{
    public record RatingRequestDto
    (
        [property: Range(1, 10, ErrorMessage = "Score must be between 1 and 10.")]
        int Score
    );
}