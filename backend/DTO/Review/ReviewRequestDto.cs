using System.ComponentModel.DataAnnotations;

namespace backend.DTO.Review
{
    public record ReviewRequestDto
    (
        [Required]
        [MaxLength(2000)]
        string Text
    );
}
