using System.Text.Json.Serialization;

namespace backend.DTOs
{
    public class TmdbSearchResponse
    {
        [JsonPropertyName("results")]
        public List<TmdbSearchItem> Results { get; set; } = [];
    }

    public class TmdbSearchItem
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;
    }

    public class TmdbMovieDetailsResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("original_title")]
        public string? OriginalTitle { get; set; }

        [JsonPropertyName("tagline")]
        public string? Tagline { get; set; }

        [JsonPropertyName("overview")]
        public string? Overview { get; set; }

        [JsonPropertyName("runtime")]
        public int? Runtime { get; set; } //in minutes

        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; } //"YYYY-MM-DD"

        [JsonPropertyName("poster_path")]
        public string? PosterPath { get; set; }

        [JsonPropertyName("backdrop_path")]
        public string? BackdropPath { get; set; }

        [JsonPropertyName("production_countries")]
        public List<TmdbCountryDto> ProductionCountries { get; set; } = [];

        [JsonPropertyName("genres")]
        public List<TmdbGenreDto> Genres { get; set; } = [];

        [JsonPropertyName("credits")]
        public TmdbCreditsDto? Credits { get; set; }

        [JsonPropertyName("keywords")]
        public TmdbKeywordsWrapper? Keywords { get; set; }

        [JsonPropertyName("release_dates")]
        public TmdbReleaseDatesWrapper? ReleaseDates { get; set; }
    }

    public class TmdbCountryDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class TmdbGenreDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class TmdbCreditsDto
    {
        [JsonPropertyName("cast")]
        public List<TmdbPersonDto> Cast { get; set; } = [];

        [JsonPropertyName("crew")]
        public List<TmdbCrewDto> Crew { get; set; } = [];
    }

    public class TmdbPersonDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("profile_path")]
        public string? ProfilePath { get; set; }
    }

    public class TmdbCrewDto : TmdbPersonDto
    {
        [JsonPropertyName("job")]
        public string? Job { get; set; }
    }

    public class TmdbKeywordsWrapper
    {
        [JsonPropertyName("keywords")]
        public List<TmdbGenreDto> Keywords { get; set; } = [];
    }

    public class TmdbReleaseDatesWrapper
    {
        [JsonPropertyName("results")]
        public List<TmdbReleaseDateCountry> Results { get; set; } = [];
    }

    public class TmdbReleaseDateCountry
    {
        [JsonPropertyName("iso_3166_1")]
        public string IsoCode { get; set; } = string.Empty;

        [JsonPropertyName("release_dates")]
        public List<TmdbReleaseDateEntry> ReleaseDates { get; set; } = [];
    }

    public class TmdbReleaseDateEntry
    {
        [JsonPropertyName("certification")]
        public string? Certification { get; set; }
    }
}
