using backend.DTO.Converters;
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
            var searchUrl = $"search/movie?query={Uri.EscapeDataString(title)}";
            if (year.HasValue)
                searchUrl += $"&year={year.Value}";

            var searchResult = await _httpClient.GetFromJsonAsync<TmdbSearchResponse>(searchUrl);
            var match = searchResult?.Results.FirstOrDefault();
            if (match is null) return null;

            var details = await _httpClient.GetFromJsonAsync<TmdbMovieDetailsResponse>(
                $"movie/{match.Id}?append_to_response=credits,keywords,release_dates&language=uk-UA"
            );
            if (details is null) return null;

            var people = new List<TmdbPersonResult>();

            // Головні актори (до 10)
            if (details.Credits?.Cast is not null)
            {
                people.AddRange(details.Credits.Cast.Take(10).Select(c => new TmdbPersonResult(
                    c.Id,
                    c.Name,
                    c.ProfilePath is not null ? $"{PosterBaseUrl}{c.ProfilePath}" : null,
                    ActorRole.Actor
                )));
            }

            // Режисери та продюсери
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

            // Сценаристи в рядок Screenplay
            var writers = details.Credits?.Crew
                .Where(c => c.Job is "Screenplay" or "Writer")
                .Select(c => c.Name)
                .Distinct()
                .ToList();
            var screenplay = writers is { Count: > 0 } ? string.Join(", ", writers) : null;

            // Віковий рейтинг (пріоритет UA, потім US)
            var ageRating = ExtractAgeRating(details.ReleaseDates);

            DateOnly? releaseDate = DateOnly.TryParse(details.ReleaseDate, out var parsedDate)
                ? parsedDate
                : null;

            return new TmdbMovieResult(
                TmdbId: details.Id,
                Title: details.Title,
                OriginalTitle: details.OriginalTitle,
                Tagline: string.IsNullOrWhiteSpace(details.Tagline) ? null : details.Tagline,
                Overview: string.IsNullOrWhiteSpace(details.Overview) ? null : details.Overview,
                DurationInSeconds: details.Runtime is > 0 ? details.Runtime.Value * 60 : null,
                ReleaseDate: releaseDate,
                PosterUrl: details.PosterPath is not null ? $"{PosterBaseUrl}{details.PosterPath}" : null,
                BackdropUrl: details.BackdropPath is not null ? $"{BackdropBaseUrl}{details.BackdropPath}" : null,
                Screenplay: screenplay,
                AgeRating: ageRating,
                Countries: details.ProductionCountries.Select(c => c.Name).ToList(),
                Genres: details.Genres.Select(g => g.Name).ToList(),
                Tags: details.Keywords?.Keywords.Select(k => k.Name).Take(10).ToList() ?? [],
                People: people
            );
        }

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
