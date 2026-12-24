using backend.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class ImportController : ControllerBase
{
    private readonly MovieImportService _importService;

    public ImportController(MovieImportService importService)
    {
        _importService = importService;
    }

    //[HttpPost("movies")]
    //public async Task<IActionResult> ImportMovies([FromQuery] int count = 20)
    //{
    //    var addedCount = await _importService.ImportFromArchiveAsync(count);
    //    return Ok(new { message = $"Імпортовано {addedCount} фільмів." });
    //}
}