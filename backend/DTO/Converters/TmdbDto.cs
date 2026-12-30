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

        [JsonPropertyName("adult")]
        public bool Adult { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("original_title")]
        public string? OriginalTitle { get; set; }

        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; }

        [JsonPropertyName("genre_ids")]
        public List<int> GenreIds { get; set; } = [];

        [JsonPropertyName("popularity")]
        public double Popularity { get; set; }

        [JsonPropertyName("vote_count")]
        public int VoteCount { get; set; }
    }

    public class TmdbMovieDetailsResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("adult")]
        public bool Adult { get; set; }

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

    public class TmdbPersonSearchResponse
    {
        [JsonPropertyName("results")]
        public List<TmdbPersonSearchItem> Results { get; set; } = [];
    }

    public class TmdbPersonSearchItem
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class TmdbPersonDetailsResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("biography")]
        public string? Biography { get; set; }

        [JsonPropertyName("birthday")]
        public string? Birthday { get; set; }

        [JsonPropertyName("deathday")]
        public string? Deathday { get; set; }

        [JsonPropertyName("place_of_birth")]
        public string? PlaceOfBirth { get; set; }

        [JsonPropertyName("profile_path")]
        public string? ProfilePath { get; set; }

        [JsonPropertyName("known_for_department")]
        public string? KnownForDepartment { get; set; }

        [JsonPropertyName("external_ids")]
        public TmdbPersonExternalIdsDto? ExternalIds { get; set; }

        [JsonPropertyName("combined_credits")]
        public TmdbCombinedCreditsDto? CombinedCredits { get; set; }
    }

    public class TmdbPersonExternalIdsDto
    {
        [JsonPropertyName("wikidata_id")]
        public string? WikidataId { get; set; }

        [JsonPropertyName("imdb_id")]
        public string? ImdbId { get; set; }
    }

    public class TmdbCombinedCreditsDto
    {
        [JsonPropertyName("cast")]
        public List<TmdbCreditEntryDto> Cast { get; set; } = [];

        [JsonPropertyName("crew")]
        public List<TmdbCreditEntryDto> Crew { get; set; } = [];
    }

    public class TmdbCreditEntryDto
    {
        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; }

        [JsonPropertyName("first_air_date")]
        public string? FirstAirDate { get; set; }

        [JsonPropertyName("character")]
        public string? Character { get; set; }

        [JsonPropertyName("job")]
        public string? Job { get; set; }
    }

    public class TmdbTvSearchResponse
    {
        [JsonPropertyName("results")]
        public List<TmdbTvSearchItem> Results { get; set; } = [];
    }

    public class TmdbTvSearchItem
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("first_air_date")]
        public string? FirstAirDate { get; set; }
    }

    public class TmdbTvDetailsResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("original_name")]
        public string? OriginalName { get; set; }

        [JsonPropertyName("tagline")]
        public string? Tagline { get; set; }

        [JsonPropertyName("overview")]
        public string? Overview { get; set; }

        [JsonPropertyName("first_air_date")]
        public string? FirstAirDate { get; set; }

        [JsonPropertyName("episode_run_time")]
        public List<int> EpisodeRunTime { get; set; } = [];

        [JsonPropertyName("poster_path")]
        public string? PosterPath { get; set; }

        [JsonPropertyName("backdrop_path")]
        public string? BackdropPath { get; set; }

        [JsonPropertyName("production_countries")]
        public List<TmdbCountryDto> ProductionCountries { get; set; } = [];

        [JsonPropertyName("genres")]
        public List<TmdbGenreDto> Genres { get; set; } = [];

        [JsonPropertyName("created_by")]
        public List<TmdbTvCreatorDto> CreatedBy { get; set; } = [];

        [JsonPropertyName("seasons")]
        public List<TmdbTvSeasonSummaryDto> Seasons { get; set; } = [];

        [JsonPropertyName("credits")]
        public TmdbCreditsDto? Credits { get; set; }

        [JsonPropertyName("keywords")]
        public TmdbTvKeywordsWrapper? Keywords { get; set; }

        [JsonPropertyName("content_ratings")]
        public TmdbContentRatingsWrapper? ContentRatings { get; set; }
    }

    public class TmdbTvCreatorDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("profile_path")]
        public string? ProfilePath { get; set; }
    }

    public class TmdbTvSeasonSummaryDto
    {
        [JsonPropertyName("season_number")]
        public int SeasonNumber { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("overview")]
        public string? Overview { get; set; }

        [JsonPropertyName("episode_count")]
        public int? EpisodeCount { get; set; }

        [JsonPropertyName("air_date")]
        public string? AirDate { get; set; }
    }

    public class TmdbTvKeywordsWrapper
    {
        [JsonPropertyName("results")]
        public List<TmdbGenreDto> Results { get; set; } = [];
    }

    public class TmdbContentRatingsWrapper
    {
        [JsonPropertyName("results")]
        public List<TmdbContentRatingEntry> Results { get; set; } = [];
    }

    public class TmdbContentRatingEntry
    {
        [JsonPropertyName("iso_3166_1")]
        public string IsoCode { get; set; } = string.Empty;

        [JsonPropertyName("rating")]
        public string? Rating { get; set; }
    }

    public class TmdbTvSeasonDetailsResponse
    {
        [JsonPropertyName("season_number")]
        public int SeasonNumber { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("overview")]
        public string? Overview { get; set; }

        [JsonPropertyName("air_date")]
        public string? AirDate { get; set; }

        [JsonPropertyName("episodes")]
        public List<TmdbTvEpisodeDto> Episodes { get; set; } = [];
    }

    public class TmdbTvEpisodeDto
    {
        [JsonPropertyName("episode_number")]
        public int EpisodeNumber { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("overview")]
        public string? Overview { get; set; }

        [JsonPropertyName("runtime")]
        public int? Runtime { get; set; } // minutes

        [JsonPropertyName("air_date")]
        public string? AirDate { get; set; }

        [JsonPropertyName("still_path")]
        public string? StillPath { get; set; }
    }
}
