using System.Text.Json;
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
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? Year { get; set; }
    }

    public sealed class FlexibleStringConverter : JsonConverter<string?>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => GetNumberString(ref reader),
                JsonTokenType.Null => null,
                _ => throw new JsonException($"Cannot convert JSON token '{reader.TokenType}' to string.")
            };
        }

        private static string GetNumberString(ref Utf8JsonReader reader)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return document.RootElement.GetRawText();
        }

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        {
            if (value is null)
                writer.WriteNullValue();
            else
                writer.WriteStringValue(value);
        }
    }
}
