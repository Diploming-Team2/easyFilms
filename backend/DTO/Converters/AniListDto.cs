using System.Text.Json.Serialization;

namespace backend.DTO.Converters
{
    public record ImportSingleAnimeRequest(
        string ArchiveIdentifier,
        int? AniListId = null,
        bool MarkAsVerified = true
    );

    public class AniListGraphQlResponse<TData>
    {
        [JsonPropertyName("data")]
        public TData? Data { get; set; }
    }

    public class AniListPageData
    {
        [JsonPropertyName("Page")]
        public AniListPageDto? Page { get; set; }
    }

    public class AniListSingleMediaData
    {
        [JsonPropertyName("Media")]
        public AniListMediaDto? Media { get; set; }
    }

    public class AniListPageDto
    {
        [JsonPropertyName("media")]
        public List<AniListMediaDto> Media { get; set; } = [];
    }

    public class AniListMediaDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public AniListTitleDto? Title { get; set; }

        [JsonPropertyName("format")]
        public string? Format { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("duration")]
        public int? Duration { get; set; } // minutes

        [JsonPropertyName("startDate")]
        public AniListFuzzyDateDto? StartDate { get; set; }

        [JsonPropertyName("countryOfOrigin")]
        public string? CountryOfOrigin { get; set; }

        [JsonPropertyName("coverImage")]
        public AniListCoverImageDto? CoverImage { get; set; }

        [JsonPropertyName("bannerImage")]
        public string? BannerImage { get; set; }

        [JsonPropertyName("genres")]
        public List<string> Genres { get; set; } = [];

        [JsonPropertyName("tags")]
        public List<AniListTagDto> Tags { get; set; } = [];

        [JsonPropertyName("staff")]
        public AniListStaffConnectionDto? Staff { get; set; }

        [JsonPropertyName("characters")]
        public AniListCharacterConnectionDto? Characters { get; set; }
    }

    public class AniListTitleDto
    {
        [JsonPropertyName("romaji")]
        public string? Romaji { get; set; }

        [JsonPropertyName("english")]
        public string? English { get; set; }

        [JsonPropertyName("native")]
        public string? Native { get; set; }
    }

    public class AniListFuzzyDateDto
    {
        [JsonPropertyName("year")]
        public int? Year { get; set; }

        [JsonPropertyName("month")]
        public int? Month { get; set; }

        [JsonPropertyName("day")]
        public int? Day { get; set; }
    }

    public class AniListCoverImageDto
    {
        [JsonPropertyName("extraLarge")]
        public string? ExtraLarge { get; set; }

        [JsonPropertyName("large")]
        public string? Large { get; set; }
    }

    public class AniListTagDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("rank")]
        public int? Rank { get; set; }

        [JsonPropertyName("isGeneralSpoiler")]
        public bool IsGeneralSpoiler { get; set; }

        [JsonPropertyName("isMediaSpoiler")]
        public bool IsMediaSpoiler { get; set; }
    }

    public class AniListStaffConnectionDto
    {
        [JsonPropertyName("edges")]
        public List<AniListStaffEdgeDto> Edges { get; set; } = [];
    }

    public class AniListStaffEdgeDto
    {
        [JsonPropertyName("role")]
        public string? Role { get; set; }

        [JsonPropertyName("node")]
        public AniListStaffNodeDto? Node { get; set; }
    }

    public class AniListCharacterConnectionDto
    {
        [JsonPropertyName("edges")]
        public List<AniListCharacterEdgeDto?> Edges { get; set; } = [];
    }

    public class AniListCharacterEdgeDto
    {
        [JsonPropertyName("voiceActors")]
        public List<AniListStaffNodeDto?>? VoiceActors { get; set; } = [];
    }

    public class AniListStaffNodeDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public AniListStaffNameDto? Name { get; set; }

        [JsonPropertyName("image")]
        public AniListStaffImageDto? Image { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("homeTown")]
        public string? HomeTown { get; set; }

        [JsonPropertyName("dateOfBirth")]
        public AniListFuzzyDateDto? DateOfBirth { get; set; }

        [JsonPropertyName("dateOfDeath")]
        public AniListFuzzyDateDto? DateOfDeath { get; set; }

        [JsonPropertyName("yearsActive")]
        public List<int?>? YearsActive { get; set; }
    }

    public class AniListStaffNameDto
    {
        [JsonPropertyName("full")]
        public string? Full { get; set; }
    }

    public class AniListStaffImageDto
    {
        [JsonPropertyName("large")]
        public string? Large { get; set; }
    }
}

