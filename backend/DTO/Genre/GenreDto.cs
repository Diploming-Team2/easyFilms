namespace backend.DTO.Genre
{
    public record GenreDto
    (
        Guid Id,
        string Name,
        string Slug //for showing the genre page when clicked on movie details page
    );
}
