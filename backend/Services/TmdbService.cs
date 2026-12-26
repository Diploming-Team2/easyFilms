using System.Net.Http.Json;
using System.Text.RegularExpressions;
using backend.DTOs;
using backend.Models;

namespace backend.Services
{
    public record TmdbPersonResult(int TmdbId, string Name, string? ImageUrl, ActorRole Role);

    public record TmdbMovieResult(
        int TmdbId,
        string Title,
        string? OriginalTitle,
        string? Tagline,
        string? Overview,
        int? DurationInSeconds,
        DateOnly? ReleaseDate,
        string? PosterUrl,
        string? BackdropUrl,
        string? Screenplay,
        string? AgeRating,
        List<string> Countries,
        List<string> Genres,
        List<string> Tags,
        List<TmdbPersonResult> People
    );
    public class TmdbService
    {
        private const string PosterBaseUrl = "https://image.tmdb.org/t/p/w500";
        private const string BackdropBaseUrl = "https://image.tmdb.org/t/p/w1280";

        private readonly HttpClient _httpClient;

        public TmdbService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<TmdbMovieResult?> FindMovieDetailsAsync(string title, int? year = null)
        {
            var (cleanTitle, extractedYear) = CleanTitleAndYear(title, year);
            if (string.IsNullOrWhiteSpace(cleanTitle)) return null;

            var searchUrl = $"search/movie?query={Uri.EscapeDataString(cleanTitle)}";
            if (extractedYear.HasValue)
                searchUrl += $"&year={extractedYear.Value}";

            var searchResult = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(searchUrl);
            var match = searchResult?.Results.FirstOrDefault();

            //if nothing is found using the year, try without
            if (match is null && extractedYear.HasValue)
            {
                searchResult = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(
                    $"search/movie?query={Uri.EscapeDataString(cleanTitle)}"
                );
                match = searchResult?.Results.FirstOrDefault();
            }

            if (match is null) return null;

            // 1. main query in Ukrainian
            var details = await _httpClient.GetFromJsonAsync<TmdbMovieDetailsResponse>(
                $"movie/{match.Id}?append_to_response=credits,keywords,release_dates&language=uk-UA"
            );
            if (details is null) return null;

            // 2. if there is no Ukrainian description on TMDB, or if the title is not in the Latin or Cyrillic script, use the en-US version.
            var finalTitle = details.Title;
            var finalOverview = string.IsNullOrWhiteSpace(details.Overview) ? null : details.Overview;
            var finalTagline = string.IsNullOrWhiteSpace(details.Tagline) ? null : details.Tagline;

            var titleNeedsEnglish = !HasCyrillicOrLatin(finalTitle);

            if (finalOverview is null || titleNeedsEnglish)
            {
                var enDetails = await _httpClient.GetFromJsonAsync<TmdbMovieDetailsResponse>(
                    $"movie/{match.Id}?language=en-US"
                );

                if (enDetails is not null)
                {
                    if (finalOverview is null && !string.IsNullOrWhiteSpace(enDetails.Overview))
                    {
                        finalOverview = enDetails.Overview;
                        finalTagline ??= string.IsNullOrWhiteSpace(enDetails.Tagline) ? null : enDetails.Tagline;
                    }

                    if (titleNeedsEnglish && !string.IsNullOrWhiteSpace(enDetails.Title))
                    {
                        finalTitle = enDetails.Title;
                    }
                }
            }

            var people = new List<TmdbPersonResult>();

            //actors (up to 10)
            if (details.Credits?.Cast is not null)
            {
                people.AddRange(details.Credits.Cast.Take(10).Select(c => new TmdbPersonResult(
                    c.Id,
                    c.Name,
                    c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                    ActorRole.Actor
                )));
            }

            //directors and producers
            if (details.Credits?.Crew is not null)
            {
                var directorsAndProducers = details.Credits.Crew
                    .Where(c => c.Job is "Director" or "Producer")
                    .Take(5)
                    .Select(c => new TmdbPersonResult(
                        c.Id,
                        c.Name,
                        c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                        c.Job == "Director" ? ActorRole.Director : ActorRole.Producer
                    ));
                people.AddRange(directorsAndProducers);
            }

            //Screenplay (scenario)
            var writers = details.Credits?.Crew
                .Where(c => c.Job is "Screenplay" or "Writer")
                .Select(c => c.Name)
                .Distinct()
                .ToList();
            var screenplay = writers is { Count: > 0 } ? string.Join(", ", writers) : null;

            DateOnly? releaseDate = DateOnly.TryParse(details.ReleaseDate, out var parsedDate)
                ? parsedDate
                : null;

            return new TmdbMovieResult(
                TmdbId: details.Id,
                Title: finalTitle,
                OriginalTitle: details.OriginalTitle,
                Tagline: finalTagline,
                Overview: finalOverview,
                DurationInSeconds: details.Runtime is > 0 ? details.Runtime.Value * 60 : null,
                ReleaseDate: releaseDate,
                PosterUrl: details.PosterPath is not null ? $"{PosterBaseUrl}{details.PosterPath}" : null,
                BackdropUrl: details.BackdropPath is not null ? $"{BackdropBaseUrl}{details.BackdropPath}" : null,
                Screenplay: screenplay,
                AgeRating: ExtractAgeRating(details.ReleaseDates),
                Countries: details.ProductionCountries.Select(c => c.Name).ToList(),
                Genres: details.Genres.Select(g => g.Name).ToList(),
                Tags: details.Keywords?.Keywords.Select(k => k.Name).Take(10).ToList() ?? [],
                People: people
            );
        }

        private static (string CleanTitle, int? Year) CleanTitleAndYear(string title, int? year)
        {
            if (!year.HasValue)
            {
                var yearMatch = Regex.Match(title, @"\b(19|20)\d{2}\b");
                if (yearMatch.Success && int.TryParse(yearMatch.Value, out var parsed))
                    year = parsed;
            }

            var clean = Regex.Replace(title, @"\[.*?\]", ""); //removes [Colorized, 4K, 60FPS]
            clean = Regex.Replace(clean, @"\(\s*\d{4}\s*\).*$", "");
            clean = Regex.Replace(clean, @"\b(19|20)\d{2}\b.*$", "");
            clean = Regex.Replace(clean, @",?\s*(Turkish|Full|Complete)\s+Movie.*$", "", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\s+", " ").Trim(' ', '-', ':', ',');

            return (clean, year);
        }

        private static bool HasCyrillicOrLatin(string text) =>
            Regex.IsMatch(text, @"[A-Za-zА-Яа-яІіЇїЄєҐґ]");

        private static string? ExtractAgeRating(TmdbReleaseDatesWrapper? wrapper)
        {
            if (wrapper is null) return null;

            foreach (var iso in new[] { "UA", "US" })
            {
                var cert = wrapper.Results
                    .FirstOrDefault(r => r.IsoCode == iso)?
                    .ReleaseDates
                    .Select(d => d.Certification)
                    .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));

                if (cert is not null) return cert;
            }

            return null;
        }
    }
}
