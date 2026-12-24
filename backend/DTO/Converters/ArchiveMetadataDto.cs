using System.Text.Json;
using System.Text.Json.Serialization;

namespace backend.DTO.Converters
{
    public class ArchiveMetadataResponse
    {
        [JsonPropertyName("d1")]
        public string? Server { get; set; }

        [JsonPropertyName("dir")]
        public string? Dir { get; set; }

        [JsonPropertyName("metadata")]
        public ArchiveItemMetadata Metadata { get; set; } = new();

        [JsonPropertyName("files")]
        public List<ArchiveFileDto> Files { get; set; } = [];
    }

    public class ArchiveItemMetadata
    {
        [JsonPropertyName("identifier")]
        public string Identifier { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("year")]
        public string? Year { get; set; }

        [JsonPropertyName("description")]
        public JsonElement? Description { get; set; }
    }

    public class ArchiveFileDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("format")]
        public string? Format { get; set; }

        [JsonPropertyName("size")]
        public string? Size { get; set; }

        [JsonPropertyName("length")]
        public string? Length { get; set; }
    }
}
