using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using backend.Infrastructure;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public record ActorBatchEnrichSummary(
        int Processed,
        int Updated,
        int Skipped,
        int Failed,
        int Remaining
    );

    public record ActorSingleEnrichResult(
        bool Success,
        int StatusCode,
        string Message,
        Guid? ActorId = null,
        string? Name = null,
        bool Updated = false,
        bool TmdbMatched = false,
        bool WikidataMatched = false
    );

    public class ActorEnrichmentService
    {
        private const int TmdbMaxConcurrency = 4;
        private const int WikipediaMaxConcurrency = 2;
        private const int ShortBioMaxLength = 300;
        private static readonly TimeSpan LazyEnrichTimeout = TimeSpan.FromSeconds(8);

        private static readonly Regex CyrillicRegex = new(@"[А-Яа-яІіЇїЄєҐґ]", RegexOptions.Compiled);
        private static readonly Regex LatinRegex = new(@"[A-Za-z]", RegexOptions.Compiled);
        private static readonly Regex SentenceEndRegex = new(
            @"(?<!\b(?:Mr|Mrs|Ms|Dr|Jr|Sr|St|Prof|Rev|Capt|Col|Gen|Lt|Sgt|vs|etc|No|U\.S|U\.K|[A-Z]))[.!?](?=\s|$)",
            RegexOptions.Compiled
        );

        private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> ActorLocks = new();
        private static readonly SemaphoreSlim BatchLock = new(1, 1);

        private readonly AppDbContext _context;
        private readonly TmdbService _tmdbService;
        private readonly WikidataService _wikidataService;
        private readonly ILogger<ActorEnrichmentService> _logger;

        public ActorEnrichmentService(
            AppDbContext context,
            TmdbService tmdbService,
            WikidataService wikidataService,
            ILogger<ActorEnrichmentService> logger)
        {
            _context = context;
            _tmdbService = tmdbService;
            _wikidataService = wikidataService;
            _logger = logger;
        }

        public async Task<ActorBatchEnrichSummary> EnrichActorsBatchAsync(
            int count = 50,
            bool onlyMissing = true,
            CancellationToken ct = default)
        {
            await BatchLock.WaitAsync(ct);
            try
            {
                var query = _context.Actors
                    .Where(a => a.ExternalId != null && a.ExternalId.StartsWith("tmdb:"));

                if (onlyMissing)
                    query = query.Where(a => a.LastEnrichedAt == null);

                var actors = await query
                    .OrderBy(a => a.LastEnrichedAt)
                    .ThenBy(a => a.Name)
                    .Take(count)
                    .ToListAsync(ct);

                if (actors.Count == 0)
                {
                    var remainingEmpty = await CountRemainingAsync(ct);
                    return new ActorBatchEnrichSummary(0, 0, 0, 0, remainingEmpty);
                }

                // 1. parse TMDB IDs and fetch TMDB person details with bounded concurrency
                var tmdbResults = new ConcurrentDictionary<Guid, TmdbPersonDetailsResult?>();
                var transientFailures = new ConcurrentDictionary<Guid, byte>();
                var actorTmdbIds = new Dictionary<Guid, int>();
                var skipped = 0;

                foreach (var actor in actors)
                {
                    if (TryParseTmdbId(actor.ExternalId, out var tmdbId))
                        actorTmdbIds[actor.Id] = tmdbId;
                    else
                        skipped++;
                }

                using (var tmdbGate = new SemaphoreSlim(TmdbMaxConcurrency, TmdbMaxConcurrency))
                {
                    var tmdbTasks = actorTmdbIds.Select(async pair =>
                    {
                        await tmdbGate.WaitAsync(ct);
                        try
                        {
                            var details = await _tmdbService.GetPersonDetailsByIdAsync(pair.Value, ct);
                            tmdbResults[pair.Key] = details;
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            _logger.LogWarning(
                                ex,
                                "TMDB person lookup failed for Actor {ActorId} (TMDB {TmdbId})",
                                pair.Key,
                                pair.Value
                            );
                            transientFailures[pair.Key] = 1;
                        }
                        finally
                        {
                            tmdbGate.Release();
                        }
                    });

                    await Task.WhenAll(tmdbTasks);
                }

                // 2. single batched Wikidata SPARQL lookup for all succeeded TMDB items
                var wikidataIds = new List<string>();
                var fallbackTmdbIds = new List<int>();

                foreach (var (actorId, tmdbId) in actorTmdbIds)
                {
                    if (transientFailures.ContainsKey(actorId)) continue;

                    if (tmdbResults.TryGetValue(actorId, out var tmdb) && !string.IsNullOrWhiteSpace(tmdb?.WikidataId))
                        wikidataIds.Add(tmdb.WikidataId);
                    else
                        fallbackTmdbIds.Add(tmdbId);
                }

                var wikidataList = await _wikidataService.GetPeopleBatchAsync(wikidataIds, fallbackTmdbIds, ct);
                var wikidataByQId = wikidataList
                    .GroupBy(w => w.WikidataId, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
                var wikidataByTmdbId = wikidataList
                    .Where(w => w.TmdbId.HasValue)
                    .GroupBy(w => w.TmdbId!.Value)
                    .ToDictionary(g => g.Key, g => g.First());

                // 3. wikipedia REST summary fallback only when TMDB biography is empty
                var wikiSummaries = new ConcurrentDictionary<Guid, WikipediaSummaryResult?>();
                var wikiTargets = new List<(Guid ActorId, string Title)>();

                foreach (var (actorId, tmdbId) in actorTmdbIds)
                {
                    if (transientFailures.ContainsKey(actorId)) continue;

                    tmdbResults.TryGetValue(actorId, out var tmdb);
                    var wikidata = ResolveWikidataMatch(tmdb, tmdbId, wikidataByQId, wikidataByTmdbId);

                    if (string.IsNullOrWhiteSpace(tmdb?.Biography) &&
                        !string.IsNullOrWhiteSpace(wikidata?.WikipediaTitle))
                    {
                        wikiTargets.Add((actorId, wikidata.WikipediaTitle));
                    }
                }

                if (wikiTargets.Count > 0)
                {
                    using var wikiGate = new SemaphoreSlim(WikipediaMaxConcurrency, WikipediaMaxConcurrency);
                    var wikiTasks = wikiTargets.Select(async target =>
                    {
                        await wikiGate.WaitAsync(ct);
                        try
                        {
                            var summary = await _wikidataService.GetWikipediaSummaryAsync(target.Title, ct);
                            wikiSummaries[target.ActorId] = summary;
                        }
                        finally
                        {
                            wikiGate.Release();
                        }
                    });

                    await Task.WhenAll(wikiTasks);
                }

                // 4. apply merged data to tracked entities and persist
                var updated = 0;
                var failed = transientFailures.Count;
                var forceOverwrite = !onlyMissing;

                foreach (var actor in actors)
                {
                    if (!actorTmdbIds.TryGetValue(actor.Id, out var tmdbId)) continue;
                    if (transientFailures.ContainsKey(actor.Id)) continue;

                    tmdbResults.TryGetValue(actor.Id, out var tmdb);
                    var wikidata = ResolveWikidataMatch(tmdb, tmdbId, wikidataByQId, wikidataByTmdbId);
                    wikiSummaries.TryGetValue(actor.Id, out var wiki);

                    var changed = ApplyEnrichment(actor, tmdb, wikidata, wiki, forceOverwrite);
                    actor.LastEnrichedAt = DateTime.UtcNow;

                    if (changed)
                        updated++;
                    else
                        skipped++;
                }

                await _context.SaveChangesAsync(ct);

                var remaining = await CountRemainingAsync(ct);
                return new ActorBatchEnrichSummary(
                    Processed: actors.Count,
                    Updated: updated,
                    Skipped: skipped,
                    Failed: failed,
                    Remaining: remaining
                );
            }
            finally
            {
                BatchLock.Release();
            }
        }

        public async Task<ActorSingleEnrichResult> EnrichActorByIdAsync(
            Guid actorId,
            bool force = false,
            CancellationToken ct = default)
        {
            var actorLock = ActorLocks.GetOrAdd(actorId, _ => new SemaphoreSlim(1, 1));
            await actorLock.WaitAsync(ct);
            try
            {
                var actor = await _context.Actors.FirstOrDefaultAsync(a => a.Id == actorId, ct);
                if (actor is null)
                    return new ActorSingleEnrichResult(false, 404, $"Actor with ID '{actorId}' not found.");

                if (!force && actor.LastEnrichedAt.HasValue)
                {
                    return new ActorSingleEnrichResult(
                        Success: true,
                        StatusCode: 200,
                        Message: $"Actor '{actor.Name}' is already enriched.",
                        ActorId: actor.Id,
                        Name: actor.Name,
                        Updated: false
                    );
                }

                int? tmdbId = TryParseTmdbId(actor.ExternalId, out var parsedId) ? parsedId : null;

                if (!tmdbId.HasValue)
                {
                    if (!force)
                    {
                        return new ActorSingleEnrichResult(
                            Success: true,
                            StatusCode: 200,
                            Message: $"Actor '{actor.Name}' has no TMDB ExternalId.",
                            ActorId: actor.Id,
                            Name: actor.Name,
                            Updated: false
                        );
                    }

                    tmdbId = await _tmdbService.FindPersonIdByNameAsync(actor.Name, ct);
                    if (tmdbId.HasValue)
                    {
                        var candidateExternalId = $"tmdb:{tmdbId.Value}";
                        var externalIdTaken = await _context.Actors
                            .AnyAsync(a => a.ExternalId == candidateExternalId && a.Id != actor.Id, ct);

                        if (!externalIdTaken)
                            actor.ExternalId = candidateExternalId;
                    }
                }

                if (!tmdbId.HasValue)
                {
                    actor.LastEnrichedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync(ct);

                    return new ActorSingleEnrichResult(
                        Success: true,
                        StatusCode: 200,
                        Message: $"No TMDB profile found for '{actor.Name}'.",
                        ActorId: actor.Id,
                        Name: actor.Name,
                        Updated: false
                    );
                }

                TmdbPersonDetailsResult? tmdb;
                try
                {
                    tmdb = await _tmdbService.GetPersonDetailsByIdAsync(tmdbId.Value, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "TMDB person lookup failed for Actor {ActorId} (TMDB {TmdbId})", actorId, tmdbId.Value);
                    return new ActorSingleEnrichResult(
                        Success: false,
                        StatusCode: 502,
                        Message: $"Failed to fetch TMDB data for '{actor.Name}'.",
                        ActorId: actor.Id,
                        Name: actor.Name
                    );
                }

                var wikidataIds = !string.IsNullOrWhiteSpace(tmdb?.WikidataId)
                    ? new[] { tmdb.WikidataId }
                    : Array.Empty<string>();
                var fallbackTmdbIds = wikidataIds.Length == 0
                    ? new[] { tmdbId.Value }
                    : Array.Empty<int>();

                var wikidataList = await _wikidataService.GetPeopleBatchAsync(wikidataIds, fallbackTmdbIds, ct);
                var wikidata = wikidataList.FirstOrDefault();

                WikipediaSummaryResult? wiki = null;
                if (string.IsNullOrWhiteSpace(tmdb?.Biography) &&
                    !string.IsNullOrWhiteSpace(wikidata?.WikipediaTitle))
                {
                    wiki = await _wikidataService.GetWikipediaSummaryAsync(wikidata.WikipediaTitle, ct);
                }

                var updated = ApplyEnrichment(actor, tmdb, wikidata, wiki, force);
                actor.LastEnrichedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(ct);

                return new ActorSingleEnrichResult(
                    Success: true,
                    StatusCode: 200,
                    Message: updated
                        ? $"Actor '{actor.Name}' has been enriched."
                        : $"Actor '{actor.Name}' was checked, but no additional external data was found.",
                    ActorId: actor.Id,
                    Name: actor.Name,
                    Updated: updated,
                    TmdbMatched: tmdb is not null,
                    WikidataMatched: wikidata is not null
                );
            }
            finally
            {
                actorLock.Release();
            }
        }

        public async Task TryEnsureEnrichedAsync(Guid actorId, CancellationToken ct = default)
        {
            var probe = await _context.Actors
                .AsNoTracking()
                .Where(a => a.Id == actorId)
                .Select(a => new { a.ExternalId, a.LastEnrichedAt })
                .FirstOrDefaultAsync(ct);

            if (probe is null || probe.LastEnrichedAt.HasValue || !TryParseTmdbId(probe.ExternalId, out _))
                return;

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(LazyEnrichTimeout);

            try
            {
                await EnrichActorByIdAsync(actorId, force: false, timeoutCts.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("Lazy enrichment timed out for Actor {ActorId}", actorId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Lazy enrichment failed for Actor {ActorId}", actorId);
            }
        }

        private Task<int> CountRemainingAsync(CancellationToken ct) =>
            _context.Actors.CountAsync(
                a => a.ExternalId != null && a.ExternalId.StartsWith("tmdb:") && a.LastEnrichedAt == null,
                ct
            );

        private static WikidataPersonResult? ResolveWikidataMatch(
            TmdbPersonDetailsResult? tmdb,
            int tmdbId,
            Dictionary<string, WikidataPersonResult> byQId,
            Dictionary<int, WikidataPersonResult> byTmdbId)
        {
            if (!string.IsNullOrWhiteSpace(tmdb?.WikidataId) &&
                byQId.TryGetValue(tmdb.WikidataId, out var byQ))
            {
                return byQ;
            }

            return byTmdbId.TryGetValue(tmdbId, out var byTmdb) ? byTmdb : null;
        }

        private static bool ApplyEnrichment(
            Actor actor,
            TmdbPersonDetailsResult? tmdb,
            WikidataPersonResult? wikidata,
            WikipediaSummaryResult? wiki,
            bool force)
        {
            var changed = false;

            // Normalize previously imported Cyrillic actor names to canonical English when TMDB provides a Latin name
            if (!string.IsNullOrWhiteSpace(tmdb?.Name) &&
                CyrillicRegex.IsMatch(actor.Name) &&
                LatinRegex.IsMatch(tmdb.Name))
            {
                var englishName = tmdb.Name.Trim();
                if (englishName.Length > 300)
                    englishName = englishName[..300];

                if (!string.Equals(actor.Name, englishName, StringComparison.Ordinal))
                {
                    actor.Name = englishName;
                    changed = true;
                }
            }

            var rawFullBio = !string.IsNullOrWhiteSpace(tmdb?.Biography)
                ? tmdb.Biography
                : wiki?.Extract;

            var fullBio = CleanBiography(rawFullBio);
            var shortBio = BuildShortBio(fullBio, wiki?.Description ?? wikidata?.Description);
            var nationality = wikidata?.Nationality ?? tmdb?.CountryOfBirth;
            var imageUrl = tmdb?.ProfileUrl ?? wiki?.ThumbnailUrl;

            var (birthDate, startOfCareer, endOfCareer) = ResolveAndValidateDates(tmdb, wikidata);

            if (ShouldApply(actor.FullBio, fullBio, force))
            {
                actor.FullBio = fullBio;
                changed = true;
            }

            if (ShouldApply(actor.ShortBio, shortBio, force))
            {
                actor.ShortBio = shortBio;
                changed = true;
            }

            if (ShouldApply(actor.Nationality, nationality, force))
            {
                actor.Nationality = nationality;
                changed = true;
            }

            if (ShouldApply(actor.ActorImageUrl, imageUrl, force))
            {
                actor.ActorImageUrl = imageUrl;
                changed = true;
            }

            // Apply validated dates (and clear previously corrupted dates when re-enriching with force=true)
            if (birthDate.HasValue && (force || !actor.BirthDate.HasValue) && actor.BirthDate != birthDate)
            {
                actor.BirthDate = birthDate;
                changed = true;
            }
            else if (force && !birthDate.HasValue && actor.BirthDate.HasValue &&
                     actor.StartOfCareer.HasValue && actor.BirthDate.Value >= actor.StartOfCareer.Value)
            {
                actor.BirthDate = null;
                changed = true;
            }

            if (startOfCareer.HasValue && (force || !actor.StartOfCareer.HasValue) && actor.StartOfCareer != startOfCareer)
            {
                actor.StartOfCareer = startOfCareer;
                changed = true;
            }
            else if (force && !startOfCareer.HasValue && actor.StartOfCareer.HasValue &&
                     actor.BirthDate.HasValue && actor.StartOfCareer.Value < actor.BirthDate.Value)
            {
                actor.StartOfCareer = null;
                changed = true;
            }

            if (endOfCareer.HasValue && (force || !actor.EndOfCareer.HasValue) && actor.EndOfCareer != endOfCareer)
            {
                actor.EndOfCareer = endOfCareer;
                changed = true;
            }
            else if (force && !endOfCareer.HasValue && actor.EndOfCareer.HasValue &&
                     ((actor.BirthDate.HasValue && actor.EndOfCareer.Value < actor.BirthDate.Value) ||
                      (actor.StartOfCareer.HasValue && actor.EndOfCareer.Value < actor.StartOfCareer.Value)))
            {
                actor.EndOfCareer = null;
                changed = true;
            }

            return changed;
        }

        private static (DateOnly? BirthDate, DateOnly? StartOfCareer, DateOnly? EndOfCareer) ResolveAndValidateDates(
            TmdbPersonDetailsResult? tmdb,
            WikidataPersonResult? wikidata)
        {
            var birthFromTmdb = tmdb?.BirthDate;
            var birthDate = birthFromTmdb ?? wikidata?.BirthDate;
            var deathDate = tmdb?.DeathDate ?? wikidata?.DeathDate;

            if (birthDate.HasValue && deathDate.HasValue && deathDate.Value < birthDate.Value)
                deathDate = null;

            var wikiStart = wikidata?.StartOfCareer;
            var tmdbStart = tmdb?.EarliestCreditDate;

            // Reject impossible Wikidata start dates (e.g. before actor was born or after death)
            if (wikiStart.HasValue)
            {
                if (birthDate.HasValue && wikiStart.Value < birthDate.Value)
                    wikiStart = null;
                else if (deathDate.HasValue && wikiStart.Value > deathDate.Value)
                    wikiStart = null;
            }

            if (tmdbStart.HasValue)
            {
                if (birthDate.HasValue && tmdbStart.Value < birthDate.Value)
                    tmdbStart = null;
            }

            DateOnly? startOfCareer;
            if (wikiStart.HasValue && tmdbStart.HasValue)
            {
                // If Wikidata P2031 is >10 years later than a plausible TMDB debut (e.g. vandalized/late entry), prefer TMDB
                var tmdbLooksRealistic = !birthDate.HasValue || tmdbStart.Value.Year >= birthDate.Value.Year + 4;
                startOfCareer = (tmdbLooksRealistic && wikiStart.Value.Year - tmdbStart.Value.Year > 10)
                    ? tmdbStart
                    : wikiStart;
            }
            else
            {
                startOfCareer = wikiStart ?? tmdbStart;
            }

            // If BirthDate came only from Wikidata and is >= StartOfCareer (e.g. "20th century" -> 2000-01-01), discard it
            if (!birthFromTmdb.HasValue && birthDate.HasValue && startOfCareer.HasValue &&
                birthDate.Value >= startOfCareer.Value)
            {
                birthDate = null;
            }

            var wikiEnd = wikidata?.EndOfCareer;
            if (wikiEnd.HasValue)
            {
                if ((birthDate.HasValue && wikiEnd.Value < birthDate.Value) ||
                    (startOfCareer.HasValue && wikiEnd.Value < startOfCareer.Value))
                {
                    wikiEnd = null;
                }
            }

            var endOfCareer = wikiEnd ?? deathDate;
            if (endOfCareer.HasValue &&
                ((birthDate.HasValue && endOfCareer.Value < birthDate.Value) ||
                 (startOfCareer.HasValue && endOfCareer.Value < startOfCareer.Value)))
            {
                endOfCareer = null;
            }

            return (birthDate, startOfCareer, endOfCareer);
        }

        private static string? CleanBiography(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var text = raw
                .Replace("\u200B", string.Empty)
                .Replace("\u200C", string.Empty)
                .Replace("\u200D", string.Empty)
                .Replace("\uFEFF", string.Empty)
                .Replace('\u00A0', ' ')
                .Replace("\r\n", "\n")
                .Replace('\r', '\n');

            // Remove leading Wikipedia header boilerplate
            text = Regex.Replace(
                text,
                @"^\s*From Wikipedia(?:\s*\([^)]*\))?,?\s*the free encyclopedia\.?\s*",
                string.Empty,
                RegexOptions.IgnoreCase
            );

            // Remove trailing Wikipedia / CC-BY-SA / IMDb attribution boilerplate
            text = Regex.Replace(
                text,
                @"\s*Description above from the Wikipedia.*?on Wikipedia\.?\s*$",
                string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );
            text = Regex.Replace(
                text,
                @"\s*From Wikipedia(?:\s*\([^)]*\))?,?\s*the free encyclopedia\.?\s*$",
                string.Empty,
                RegexOptions.IgnoreCase
            );
            text = Regex.Replace(
                text,
                @"\s*Source:\s*Article\s+"".*?""\s+from Wikipedia.*$",
                string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );
            text = Regex.Replace(
                text,
                @"\s*\[biography\s*\(excerpted\)\s*from Wikipedia\]\s*",
                string.Empty,
                RegexOptions.IgnoreCase
            );
            text = Regex.Replace(
                text,
                @"\s*-\s*IMDb\s+mini\s+biography\s+by:.*$",
                string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );
            text = Regex.Replace(
                text,
                @"\s*-\s*Wiki\s*$",
                string.Empty,
                RegexOptions.IgnoreCase
            );

            text = Regex.Replace(text, @"[ \t]+", " ");
            text = Regex.Replace(text, @" *\n *", "\n");
            text = Regex.Replace(text, @"\n{3,}", "\n\n").Trim();

            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        private static bool ShouldApply(string? currentValue, string? candidateValue, bool force)
        {
            if (string.IsNullOrWhiteSpace(candidateValue))
                return false;

            if (force)
                return !string.Equals(currentValue, candidateValue, StringComparison.Ordinal);

            return string.IsNullOrWhiteSpace(currentValue);
        }

        private static string? BuildShortBio(string? fullBio, string? fallbackDescription)
        {
            if (!string.IsNullOrWhiteSpace(fullBio))
            {
                var normalized = Regex.Replace(fullBio, @"\s+", " ").Trim();
                if (normalized.Length <= ShortBioMaxLength)
                    return normalized;

                // Try to end cleanly on a real sentence boundary (avoiding Mr., Mrs., Ms., Dr., U.S., etc.)
                var slice = normalized[..ShortBioMaxLength];
                var matches = SentenceEndRegex.Matches(slice);
                for (var i = matches.Count - 1; i >= 0; i--)
                {
                    if (matches[i].Index >= 80)
                        return slice[..(matches[i].Index + 1)].Trim();
                }

                // Otherwise cut on the last word boundary
                var cutLimit = ShortBioMaxLength - 3;
                var lastSpace = normalized.LastIndexOf(' ', cutLimit);
                var cutIndex = lastSpace >= 80 ? lastSpace : cutLimit;
                return normalized[..cutIndex].TrimEnd(' ', ',', ';', '-') + "...";
            }

            if (string.IsNullOrWhiteSpace(fallbackDescription))
                return null;

            var cleanFallback = Regex.Replace(fallbackDescription, @"\s+", " ").Trim();
            return cleanFallback.Length <= ShortBioMaxLength
                ? cleanFallback
                : cleanFallback[..(ShortBioMaxLength - 3)].TrimEnd() + "...";
        }

        private static bool TryParseTmdbId(string? externalId, out int tmdbId)
        {
            tmdbId = 0;
            if (string.IsNullOrWhiteSpace(externalId))
                return false;

            const string prefix = "tmdb:";
            if (!externalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            return int.TryParse(externalId[prefix.Length..], out tmdbId) && tmdbId > 0;
        }
    }
}

