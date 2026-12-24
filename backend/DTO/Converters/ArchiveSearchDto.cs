using System.Text.Json.Serialization;

namespace backend.DTO.Converters
{
    public class ArchiveSearchResponse
    {
        [JsonPropertyName("response")]
        public ArchiveResponseBody Response { get; set; } = new();
    }

    public class ArchiveResponseBody
    {
        [JsonPropertyName("docs")]
        public List<ArchiveMovieDoc> Docs { get; set; } = [];
    }

    public class ArchiveMovieDoc
    {
        [JsonPropertyName("identifier")]
        public string Identifier { get; set; } = "";

        [JsonPropertyName("title")]
        public string Title { get; set; } = "";

        [JsonPropertyName("year")]
        public string? Year { get; set; }
    }
}
