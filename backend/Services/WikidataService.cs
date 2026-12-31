using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace backend.Services
{
    public record WikidataPersonResult(
        string WikidataId,
        int? TmdbId,
        string? Nationality,
        DateOnly? BirthDate,
        DateOnly? DeathDate,
        DateOnly? StartOfCareer,
        DateOnly? EndOfCareer,
        string? Description,
        string? WikipediaTitle
    );

    public record WikipediaSummaryResult(
        string? Description,
        string? Extract,
        string? ThumbnailUrl
    );

    public class WikidataService
    {
        private const string SparqlEndpoint = "https://query.wikidata.org/sparql";
        private const string WikipediaSummaryBaseUrl = "https://en.wikipedia.org/api/rest_v1/page/summary/";
        private const int MaxBatchSize = 40;

        private static readonly Regex WikidataIdRegex = new(@"^Q\d+$", RegexOptions.Compiled);
        private static readonly Regex WikidataDateRegex = new(@"^\+?(\d{4})-(\d{2})-(\d{2})", RegexOptions.Compiled);

        private readonly HttpClient _httpClient;
        private readonly ILogger<WikidataService> _logger;

        public WikidataService(HttpClient httpClient, ILogger<WikidataService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<IReadOnlyList<WikidataPersonResult>> GetPeopleBatchAsync(
            IReadOnlyCollection<string> wikidataIds,
            IReadOnlyCollection<int>? tmdbIds = null,
            CancellationToken ct = default)
        {
            var validQIds = wikidataIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Where(id => WikidataIdRegex.IsMatch(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var validTmdbIds = (tmdbIds ?? [])
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (validQIds.Count == 0 && validTmdbIds.Count == 0)
                return [];

            var aggregated = new Dictionary<string, MutableWikidataPerson>(StringComparer.Ordinal);

            foreach (var qChunk in validQIds.Chunk(MaxBatchSize))
            {
                await ExecuteSparqlChunkAsync(qChunk, [], aggregated, ct);
            }

            foreach (var tmdbChunk in validTmdbIds.Chunk(MaxBatchSize))
            {
                await ExecuteSparqlChunkAsync([], tmdbChunk, aggregated, ct);
            }

            return aggregated.Values
                .Select(p => p.ToResult())
                .ToList();
        }

        public async Task<WikipediaSummaryResult?> GetWikipediaSummaryAsync(
            string articleTitle,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(articleTitle))
                return null;

            var slug = Uri.EscapeDataString(articleTitle.Trim().Replace(' ', '_'));
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{WikipediaSummaryBaseUrl}{slug}");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            try
            {
                using var response = await _httpClient.SendAsync(request, ct);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return null;

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Wikipedia summary lookup returned {StatusCode} for {Title}",
                        response.StatusCode,
                        articleTitle
                    );
                    return null;
                }

                var payload = await response.Content.ReadFromJsonAsync<WikipediaSummaryDto>(ct);
                if (payload is null || string.Equals(payload.Type, "disambiguation", StringComparison.OrdinalIgnoreCase))
                    return null;

                var extract = string.IsNullOrWhiteSpace(payload.Extract) ? null : payload.Extract.Trim();
                var description = string.IsNullOrWhiteSpace(payload.Description) ? null : payload.Description.Trim();
                var thumbnail = string.IsNullOrWhiteSpace(payload.Thumbnail?.Source) ? null : payload.Thumbnail.Source.Trim();

                return new WikipediaSummaryResult(description, extract, thumbnail);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Wikipedia summary lookup failed for {Title}", articleTitle);
                return null;
            }
        }

        private async Task ExecuteSparqlChunkAsync(
            IReadOnlyCollection<string> wikidataIds,
            IReadOnlyCollection<int> tmdbIds,
            Dictionary<string, MutableWikidataPerson> target,
            CancellationToken ct)
        {
            var sparql = BuildSparqlQuery(wikidataIds, tmdbIds);

            using var request = new HttpRequestMessage(HttpMethod.Post, SparqlEndpoint)
            {
                Content = new FormUrlEncodedContent([new KeyValuePair<string, string>("query", sparql)])
            };
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/sparql-results+json"));

            try
            {
                using var response = await _httpClient.SendAsync(request, ct);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Wikidata SPARQL query returned {StatusCode} for {QCount} Q-IDs and {TmdbCount} TMDB IDs",
                        response.StatusCode,
                        wikidataIds.Count,
                        tmdbIds.Count
                    );
                    return;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

                if (!doc.RootElement.TryGetProperty("results", out var results) ||
                    !results.TryGetProperty("bindings", out var bindings) ||
                    bindings.ValueKind != JsonValueKind.Array)
                {
                    return;
                }

                foreach (var binding in bindings.EnumerateArray())
                {
                    var itemUri = GetBindingValue(binding, "item");
                    var qId = ExtractWikidataId(itemUri);
                    if (qId is null) continue;

                    if (!target.TryGetValue(qId, out var person))
                    {
                        person = new MutableWikidataPerson(qId);
                        target[qId] = person;
                    }

                    if (!person.TmdbId.HasValue &&
                        int.TryParse(GetBindingValue(binding, "tmdbId"), out var parsedTmdbId))
                    {
                        person.TmdbId = parsedTmdbId;
                    }

                    var nationality = GetBindingValue(binding, "nationalityLabel");
                    if (!string.IsNullOrWhiteSpace(nationality) && !WikidataIdRegex.IsMatch(nationality))
                    {
                        person.Nationalities.Add(NormalizeCountryLabel(nationality.Trim()));
                    }

                    var birth = ParseWikidataDate(GetBindingValue(binding, "birthDate"));
                    if (birth.HasValue && (!person.BirthDate.HasValue || birth.Value < person.BirthDate.Value))
                        person.BirthDate = birth.Value;

                    var death = ParseWikidataDate(GetBindingValue(binding, "deathDate"));
                    if (death.HasValue && (!person.DeathDate.HasValue || death.Value > person.DeathDate.Value))
                        person.DeathDate = death.Value;

                    var start = ParseWikidataDate(GetBindingValue(binding, "startWork"));
                    if (start.HasValue && (!person.StartOfCareer.HasValue || start.Value < person.StartOfCareer.Value))
                        person.StartOfCareer = start.Value;

                    var end = ParseWikidataDate(GetBindingValue(binding, "endWork"));
                    if (end.HasValue && (!person.EndOfCareer.HasValue || end.Value > person.EndOfCareer.Value))
                        person.EndOfCareer = end.Value;

                    var description = GetBindingValue(binding, "description");
                    if (person.Description is null && !string.IsNullOrWhiteSpace(description))
                        person.Description = description.Trim();

                    var wikiTitle = GetBindingValue(binding, "wikiTitle");
                    if (person.WikipediaTitle is null && !string.IsNullOrWhiteSpace(wikiTitle))
                        person.WikipediaTitle = wikiTitle.Trim();
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "Wikidata SPARQL request failed for {QCount} Q-IDs and {TmdbCount} TMDB IDs",
                    wikidataIds.Count,
                    tmdbIds.Count
                );
            }
        }

        private static string BuildSparqlQuery(
            IReadOnlyCollection<string> wikidataIds,
            IReadOnlyCollection<int> tmdbIds)
        {
            var sb = new StringBuilder();
            sb.AppendLine("SELECT DISTINCT ?item ?tmdbId ?nationalityLabel ?birthDate ?deathDate ?startWork ?endWork ?description ?wikiTitle WHERE {");

            if (wikidataIds.Count > 0)
            {
                var values = string.Join(" ", wikidataIds.Select(id => $"wd:{id}"));
                sb.AppendLine($"  VALUES ?item {{ {values} }}");
                sb.AppendLine("  OPTIONAL { ?item wdt:P4985 ?tmdbId . }");
            }
            else
            {
                var values = string.Join(" ", tmdbIds.Select(id => $"\"{id}\""));
                sb.AppendLine($"  VALUES ?tmdbId {{ {values} }}");
                sb.AppendLine("  ?item wdt:P4985 ?tmdbId .");
            }

            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?item wdt:P27 ?nationality .");
            sb.AppendLine("    ?nationality rdfs:label ?nationalityLabel .");
            sb.AppendLine("    FILTER(LANG(?nationalityLabel) = \"en\")");
            sb.AppendLine("  }");
            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?item p:P569 ?birthStmt .");
            sb.AppendLine("    ?birthStmt a wikibase:BestRank ; psv:P569 ?birthNode .");
            sb.AppendLine("    ?birthNode wikibase:timeValue ?birthDate ; wikibase:timePrecision ?birthPrecision .");
            sb.AppendLine("    FILTER(?birthPrecision >= 9)");
            sb.AppendLine("  }");
            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?item p:P570 ?deathStmt .");
            sb.AppendLine("    ?deathStmt a wikibase:BestRank ; psv:P570 ?deathNode .");
            sb.AppendLine("    ?deathNode wikibase:timeValue ?deathDate ; wikibase:timePrecision ?deathPrecision .");
            sb.AppendLine("    FILTER(?deathPrecision >= 9)");
            sb.AppendLine("  }");
            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?item p:P2031 ?startStmt .");
            sb.AppendLine("    ?startStmt a wikibase:BestRank ; psv:P2031 ?startNode .");
            sb.AppendLine("    ?startNode wikibase:timeValue ?startWork ; wikibase:timePrecision ?startPrecision .");
            sb.AppendLine("    FILTER(?startPrecision >= 9)");
            sb.AppendLine("  }");
            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?item p:P2032 ?endStmt .");
            sb.AppendLine("    ?endStmt a wikibase:BestRank ; psv:P2032 ?endNode .");
            sb.AppendLine("    ?endNode wikibase:timeValue ?endWork ; wikibase:timePrecision ?endPrecision .");
            sb.AppendLine("    FILTER(?endPrecision >= 9)");
            sb.AppendLine("  }");
            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?item schema:description ?description .");
            sb.AppendLine("    FILTER(LANG(?description) = \"en\")");
            sb.AppendLine("  }");
            sb.AppendLine("  OPTIONAL {");
            sb.AppendLine("    ?article schema:about ?item ;");
            sb.AppendLine("             schema:isPartOf <https://en.wikipedia.org/> ;");
            sb.AppendLine("             schema:name ?wikiTitle .");
            sb.AppendLine("  }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        private static string? GetBindingValue(JsonElement binding, string variableName)
        {
            if (binding.TryGetProperty(variableName, out var prop) &&
                prop.TryGetProperty("value", out var val) &&
                val.ValueKind == JsonValueKind.String)
            {
                return val.GetString();
            }

            return null;
        }

        private static string? ExtractWikidataId(string? uri)
        {
            if (string.IsNullOrWhiteSpace(uri)) return null;
            var idx = uri.LastIndexOf('/');
            var candidate = idx >= 0 ? uri[(idx + 1)..] : uri;
            return WikidataIdRegex.IsMatch(candidate) ? candidate : null;
        }

        private static DateOnly? ParseWikidataDate(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var match = WikidataDateRegex.Match(raw.Trim());
            if (!match.Success) return null;

            if (!int.TryParse(match.Groups[1].Value, out var year) || year is < 1800 or > 2100)
                return null;

            if (!int.TryParse(match.Groups[2].Value, out var month))
                month = 1;
            if (!int.TryParse(match.Groups[3].Value, out var day))
                day = 1;

            //wikidata sometimes encodes unknown month/day as "00" (e.g. "1979-00-00T00:00:00Z")
            month = Math.Clamp(month, 1, 12);
            var maxDay = DateTime.DaysInMonth(year, month);
            day = Math.Clamp(day, 1, maxDay);

            return new DateOnly(year, month, day);
        }

        private static string NormalizeCountryLabel(string label) =>
            label.Trim().ToLowerInvariant() switch
            {
                "united states of america" or "usa" => "United States",
                "united kingdom of great britain and ireland"
                    or "kingdom of great britain"
                    or "great britain" => "United Kingdom",
                "kingdom of italy" or "italian social republic" => "Italy",
                "kingdom of the netherlands" => "Netherlands",
                "state of malta" or "crown colony of malta" => "Malta",
                "dominion of india" or "british raj" => "India",
                "empire of japan" => "Japan",
                "republic of ireland" => "Ireland",
                "german empire" or "weimar republic" or "nazi germany" or "west germany" or "east germany" => "Germany",
                "french third republic" or "french fourth republic" => "France",
                "russian empire" => "Russia",
                _ => label.Trim()
            };

        private sealed class MutableWikidataPerson(string wikidataId)
        {
            public string WikidataId { get; } = wikidataId;
            public int? TmdbId { get; set; }
            public List<string> Nationalities { get; } = [];
            public DateOnly? BirthDate { get; set; }
            public DateOnly? DeathDate { get; set; }
            public DateOnly? StartOfCareer { get; set; }
            public DateOnly? EndOfCareer { get; set; }
            public string? Description { get; set; }
            public string? WikipediaTitle { get; set; }

            public WikidataPersonResult ToResult()
            {
                var distinctNationalities = Nationalities
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var nationality = distinctNationalities.Count > 0
                    ? string.Join(", ", distinctNationalities)
                    : null;

                return new WikidataPersonResult(
                    WikidataId,
                    TmdbId,
                    nationality,
                    BirthDate,
                    DeathDate,
                    StartOfCareer,
                    EndOfCareer,
                    Description,
                    WikipediaTitle
                );
            }
        }

        private sealed class WikipediaSummaryDto
        {
            [JsonPropertyName("type")]
            public string? Type { get; set; }

            [JsonPropertyName("description")]
            public string? Description { get; set; }

            [JsonPropertyName("extract")]
            public string? Extract { get; set; }

            [JsonPropertyName("thumbnail")]
            public WikipediaThumbnailDto? Thumbnail { get; set; }
        }

        private sealed class WikipediaThumbnailDto
        {
            [JsonPropertyName("source")]
            public string? Source { get; set; }
        }
    }
}

