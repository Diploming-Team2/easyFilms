# Content Import & Actor Enrichment System (`easyFilms` Backend)

This document explains how automated content importing and actor profile enrichment work in the ASP.NET Core backend: external APIs used, service architecture, database deduplication rules, every API endpoint, and exact request/response JSON formats.

---

## 1. High-Level Architecture

The importer separates **playable video sources** from **structured metadata sources**:

- **Archive.org** supplies direct playable `.mp4` URLs (single files for movies/cartoons/anime films, or multi-`.mp4` packs for TV series) and fallback titles/descriptions/thumbnails.
- **YouTube Data API v3** supplies embeddable YouTube URLs (`https://www.youtube.com/embed/{videoId}`) for free/public-domain/Creative Commons movies, cartoons, official trailers (`MediaType.Trailer`), and interviews (`MediaType.Interview`), paired with TMDB metadata when available.
- **TMDB API v3** supplies primary metadata, posters/backdrops, age ratings, countries, genres, tags, cast/crew, TV seasons, and episode stills (`ThumbnailUrl`).
- **AniList GraphQL API v2** supplies anime-specific metadata, wide banners (`BackdropUrl`), non-spoiler tags, and Japanese voice actors (`ActorRole.VoiceActor`) with full biographies and career years in a single GraphQL request.
- **Wikidata SPARQL API + Wikipedia REST API** enrich TMDB actors with exact citizenship (`Nationality`), career start/end years (`StartOfCareer` / `EndOfCareer`), and fallback biographies for classic Archive.org actors.

```mermaid
flowchart LR
    Admin["Admin / Swagger / UI"] --> IC["ImportController (/api/import/*)"]
    User["User / Frontend"] --> AC["ActorsController (GET /api/Actors/{id})"]

    IC --> MIS["MovieImportService"]
    IC --> AIS["AnimeImportService"]
    IC --> SIS["SeriesImportService"]
    IC --> YIS["YouTubeImportService"]
    IC --> AES["ActorEnrichmentService"]
    AC -->|"Lazy enrich if LastEnrichedAt == null"| AES

    MIS --> AO["ArchiveOrgService"]
    MIS --> TMDB["TmdbService"]

    AIS --> AO
    AIS --> AL["AniListService"]

    SIS --> AO
    SIS --> TMDB

    YIS --> YT["YouTubeService"]
    YIS --> TMDB

    AES --> TMDB
    AES --> WD["WikidataService (SPARQL + Wikipedia)"]

    MIS --> DB[("PostgreSQL (AppDbContext)")]
    AIS --> DB
    SIS --> DB
    YIS --> DB
    AES --> DB
```

---

## 2. External APIs Used

| API | Base URL | Auth / Key | Rate Limit / Politeness | Used For |
|---|---|---|---|---|
| **Archive.org** | `https://archive.org/` | None (public) | Standard HTTP | Searching collections/topics (`advancedsearch.php`) and fetching `.mp4` file URLs (`metadata/{id}`) |
| **YouTube Data API v3** | `https://www.googleapis.com/youtube/v3/` | API key (`YouTube:ApiKey` in User Secrets / env / AWS Secrets Manager) | 10,000 units/day (`search.list` = 100 units; `playlistItems.list` & batched `videos.list` = 1 unit each) | Embeddable movies, cartoons, trailers, and interviews via search, playlists, or single video URLs/IDs |
| **TMDB API v3** | `https://api.themoviedb.org/3/` | Bearer token (`Tmdb:ReadAccessToken` in User Secrets / env / AWS Secrets Manager) | ~40 req/sec (batch actor enrich capped at 4 concurrent calls) | Movies, Cartoons, TV Series, TV Seasons/Episodes, Person profiles + `external_ids` + `combined_credits` |
| **AniList GraphQL v2** | `https://graphql.anilist.co/` | None (public read-only) | ~30–90 req/min (reads `X-RateLimit-Remaining`, retries once on `429` with `Retry-After`) | Anime metadata, cover/banner art, tags, staff, Japanese voice actors (`VoiceActor`) |
| **Wikidata SPARQL** | `https://query.wikidata.org/sparql` | None (requires custom `User-Agent` header) | Batched POST queries (up to 40 actors per request) | Exact `Nationality` (`P27`), `BirthDate` (`P569`), `DeathDate` (`P570`), `StartOfCareer` (`P2031`), `EndOfCareer` (`P2032`), Wikipedia article title |
| **Wikipedia REST API** | `https://en.wikipedia.org/api/rest_v1/page/summary/` | None (requires custom `User-Agent` header) | Max 2 concurrent requests; called **only** when TMDB `biography` is empty | Fallback `FullBio` (`extract`), `ShortBio` (`description`), and `ActorImageUrl` (`thumbnail.source`) |

All `HttpClient` registrations and DI bindings live in `backend/Program.cs`.

---

## 3. Database & Deduplication Conventions

### `ExternalId` Key Formats (Unique Filtered Indexes)
Both `MediaItems.ExternalId` and `Actors.ExternalId` have unique filtered indexes (`WHERE "ExternalId" IS NOT NULL`). Prefixes prevent collisions between content sources:

| Entity | Content Type | `ExternalId` Format | Why |
|---|---|---|---|
| `MediaItem` | Single-file Movie / Cartoon / Anime | `{archiveIdentifier}` (e.g. `night_of_the_living_dead`) | 1 Archive.org page = 1 video file |
| `MediaItem` | YouTube Movie / Trailer / Interview / Cartoon / Anime | `youtube:{videoId}` (e.g. `youtube:dQw4w9WgXcQ`) | Prevents duplicates per YouTube video; stores embed URL `https://www.youtube.com/embed/{videoId}` in `HlsPlaylistUrl` |
| `MediaItem` | Episodic Anime (AniList matched) | `anilist:{aniListId}` (fallback `archive-anime:{id}`) | Multi-`.mp4` anime packs save with `Seasons` + `Episodes` (`HlsPlaylistUrl = null`) |
| `MediaItem` | Episodic Series (TMDB matched) | `tmdb-tv:{tmdbTvId}` (e.g. `tmdb-tv:1396`) | Allows importing Season 1 and Season 2 from **different** Archive.org pages into the **same** `MediaItem` without creating duplicates |
| `MediaItem` | Episodic Series (no TMDB match) | `archive-series:{archiveIdentifier}` | Fallback deduplication when TMDB lookup returns null |
| `Actor` | Imported via TMDB (movies/cartoons/series) | `tmdb:{tmdbPersonId}` (e.g. `tmdb:31`) | Exact ID linking to TMDB `/person/{id}` and Wikidata (`P4985`) |
| `Actor` | Imported via AniList (anime) | `anilist:{aniListStaffId}` (e.g. `anilist:95001`) | Prevents colliding with TMDB numeric IDs; profile fields are filled immediately on import |

### Key Rules
- **Single-file vs. Episodic invariant:** `Series`, `Cartoon`, and `Anime` may have `Seasons` and `Episodes`. A `MediaItem` never has both a direct `HlsPlaylistUrl` and `Seasons` (series always save `HlsPlaylistUrl = null`; episode `.mp4` URLs live on `Episode.HlsPlaylistUrl`). Frontend checks `MediaDetailsDto.HasSeasons` (`m.Seasons.Any()`).
- **Canonical English Genres:** `Genre.Name` and `Genre.Slug` are stored in canonical English (mapped via `TmdbGenreMap` for all 19 movie + 8 TV TMDB genre IDs, and aligned in `AniListService.CanonicalGenreMap`, e.g., `Sci-Fi` -> `Science Fiction` / `science-fiction`). Frontend localizes genre names via `genre.slug`.
- **Auto-classification (`ResolveMediaType`):** In `MovieImportService` and `SeriesImportService`, items with TMDB genre `animation` (or `defaultType == Cartoon`) are automatically saved as `Anime` if `Countries` contains `"Japan"` or `Tags` contains `"anime"`; otherwise `Cartoon`.
- **Verification safety (`IsVerified`):** Batch imports default to `IsVerified = false`. Single imports set `IsVerified = markAsVerified && externalMetadataMatched` so items with no TMDB/AniList match are not accidentally marked verified.
- **Per-item save isolation & cross-source deduplication:** Batch loops call `SaveChangesAsync()` per item and run `_context.ChangeTracker.Clear()` inside `catch`, preventing one bad item from rolling back the batch or causing unique-index collisions on newly created `Genres` / `Actors`. In addition to unique `ExternalId` checks, both YouTube and Archive.org importers deduplicate by in-batch `TmdbId` and database `(Type, Title, ReleaseDate)` so the same TMDB movie/cartoon is never inserted multiple times across playlists or sources.
- **Prioritized TMDB matching & sanity guards:** `TmdbService.ExtractPrioritizedMovieTitleCandidates` splits multi-part titles (`|`, ` - `) and searches specific titles before studio/franchise prefixes (e.g. `"1958 Noveltoon - Grateful Gus - tv print"` -> `"Grateful Gus"`, `"Looney tunes - Plane Dippy"` -> `"Plane Dippy"`), skipping bare studio fallbacks. `FindMovieDetailsByCandidatesAsync` scores candidates by normalized title similarity, year proximity (never using YouTube upload year), dynamic `Animation` genre requirement (`mediaType=Cartoon`/`Anime`), and a runtime compatibility guard across the top 4 candidates.
- **Actor enrichment tracking (`Actor.LastEnrichedAt`):** Set to `DateTime.UtcNow` once TMDB/Wikidata enrichment succeeds without transient network errors, preventing repeated external calls for obscure actors with genuinely empty bios.

---

## 4. Services & Methods Reference

### External API Clients

#### `ArchiveOrgService` (`backend/Services/ArchiveOrgService.cs`)
- `SearchFeatureFilmsAsync(count, page, sortBy)` — wrapper calling `SearchByCollectionAsync("feature_films", ...)`.
- `SearchByCollectionAsync(collection, topic, count, page, sortBy)` — queries `advancedsearch.php` with `mediatype:(movies)`, optional `collection:(...)` and `subject:("...")`, and sorting:
  - `ArchiveSortBy.Downloads` -> `sort[]=downloads+desc`
  - `ArchiveSortBy.Date` -> `sort[]=date+desc&sort[]=downloads+desc`
- `GetMovieDetailsAsync(identifier)` — fetches `metadata/{id}`, picks the largest `.mp4` file, extracts year, duration, HTML-stripped description, and fallback poster (`https://archive.org/services/img/{id}`).
- `GetSeriesDetailsAsync(identifier, defaultSeasonNumber, ct)` — fetches `metadata/{id}`, extracts **all** `.mp4` files, deduplicates derivative copies (`.ia.mp4`, `_512kb.mp4`), filters out trailers/promos/samples when episodes exist, preserves subfolder URL paths, and parses `(SeasonNumber, EpisodeNumber, CleanTitle)` from patterns like `S01E02`, `1x02`, `Season 1 Episode 2`, `Ep 02`, `01 - Title`, or sequential fallback.

#### `TmdbService` (`backend/Services/TmdbService.cs`)
- **Movies:**
  - `FindMovieDetailsAsync(title, year)` — cleans Archive.org noise (including glued CamelCase IDs like `TheFastandtheFuriousJohnIreland1954goofyrip`), searches `/search/movie?include_adult=false&language=en-US` (with year, then without year fallback), and loads full details.
  - `GetMovieDetailsByIdAsync(tmdbId)` — calls `movie/{id}?append_to_response=credits,keywords,release_dates&language=en-US`, skips `adult: true` items, maps genres to canonical English via `TmdbGenreMap`, and extracts top 10 cast + 5 directors/producers + writers + age rating.
- **TV Series:**
  - `FindTvDetailsAsync(title, year, ct)` — strips series suffixes (`Season 1`, `Complete Series`, `S01`), searches `/search/tv`, and loads details.
  - `GetTvDetailsByIdAsync(tmdbTvId, ct)` — calls `tv/{id}?append_to_response=credits,keywords,content_ratings&language=en-US`, extracting `created_by`, `episode_run_time`, `seasons`, `content_ratings`, and `keywords.results`.
  - `GetTvSeasonDetailsAsync(tmdbTvId, seasonNumber, ct)` — calls `tv/{id}/season/{seasonNumber}?language=en-US` to get official season title/overview and per-episode titles, overviews, runtimes, air dates, and `still_path` thumbnails.
- **People (Actors):**
  - `GetPersonDetailsByIdAsync(tmdbId, ct)` — calls `person/{id}?append_to_response=external_ids,combined_credits&language=en-US`, returning `Biography`, `BirthDate`, `DeathDate`, normalized `CountryOfBirth`, `ProfileUrl`, `WikidataId`, and `EarliestCreditDate` (filtering out `"Self"`/archive-footage appearances when possible).
  - `FindPersonIdByNameAsync(name, ct)` — fallback name lookup on `/search/person` for manually created actors without `ExternalId`.

#### `AniListService` (`backend/Services/AniListService.cs`)
- `FindAnimeDetailsAsync(title, year, ct)` — cleans Archive.org anime tags (`[1080p]`, `Subbed`, `OVA`, etc.), runs a GraphQL `Page` query (`type: ANIME, isAdult: false`), and scores top 5 candidates by token overlap + release year bonus (±1) + standalone format bonus (`MOVIE`/`OVA`/`SPECIAL`) to avoid false matches on random uploads.
- `GetAnimeDetailsByIdAsync(aniListId, ct)` — fetches exact anime by AniList ID (`isAdult: false`).
- Both methods pull title, cleaned description (HTML/markdown/spoilers stripped), cover + wide banner, duration, start date, country, canonical genres, non-spoiler tags, screenplay/directors/producers, and Japanese voice actors (`ActorRole.VoiceActor`) with full bio/birth/hometown/`yearsActive` in **one** request.

#### `WikidataService` (`backend/Services/WikidataService.cs`)
- `GetPeopleBatchAsync(wikidataIds, tmdbIds, ct)` — executes chunked (max 40 per request) `POST` SPARQL queries against `query.wikidata.org/sparql`, matching either by `VALUES ?item { wd:Q... }` or by TMDB ID (`wdt:P4985`), returning `Nationality` (`P27`), `BirthDate` (`P569`), `DeathDate` (`P570`), `StartOfCareer` (`P2031`), `EndOfCareer` (`P2032`), English `description`, and English Wikipedia article title.
- `GetWikipediaSummaryAsync(articleTitle, ct)` — fetches `/api/rest_v1/page/summary/{title}` (skipping disambiguation pages) as a biography/thumbnail fallback.

---

### Orchestration / Import Services

#### `MovieImportService` (`backend/Services/MovieImportService.cs`)
- `ImportMoviesAsync(count, page, collection, topic, defaultType, requireTmdb, sortBy)` — batch-imports Movies or Cartoons from Archive.org + TMDB, skipping existing `ExternalId`s, items without `.mp4`, or items without TMDB match (when `requireTmdb == true`), and tracks how many items were reclassified as `Anime` (`ClassifiedAsAnime`).
- `ImportSingleMovieAsync(archiveIdentifier, tmdbId, markAsVerified, defaultType)` — imports a single movie or cartoon by Archive.org ID or full `https://archive.org/details/...` URL, with optional manual `tmdbId` override.

#### `AnimeImportService` (`backend/Services/AnimeImportService.cs`)
- `ImportAnimeBatchAsync(count, page, collection, topic, requireAniList, sortBy, ct)` — batch-imports anime `.mp4` items from Archive.org paired with AniList metadata, genres, and pre-enriched `anilist:{id}` voice actors/staff.
- `ImportSingleAnimeAsync(archiveIdentifier, aniListId, markAsVerified, ct)` — imports a single anime by Archive.org URL/ID with optional manual `aniListId` override.

#### `SeriesImportService` (`backend/Services/SeriesImportService.cs`)
- `ImportSeriesBatchAsync(count, page, collection, topic, minEpisodes, requireTmdb, sortBy, ct)` — batch-imports multi-episode Archive.org items (`Episodes.Count >= minEpisodes`) paired with TMDB TV + Season APIs.
- `ImportSingleSeriesAsync(archiveIdentifier, tmdbTvId, defaultSeasonNumber, mediaTypeOverride, markAsVerified, ct)` — imports a complete series pack or appends a new season/missing episodes to an existing series (`ExternalId = "tmdb-tv:{id}"`), idempotently skipping already-imported `EpisodeNumber`s.

#### `ActorEnrichmentService` (`backend/Services/ActorEnrichmentService.cs`)
- `EnrichActorsBatchAsync(count, onlyMissing, ct)` — enriches up to `count` TMDB actors in parallel (TMDB max 4 concurrent -> 1 batched Wikidata SPARQL call -> Wikipedia fallback max 2 concurrent only for empty bios), serialized via `BatchLock`, returning counts plus `Remaining`.
- `EnrichActorByIdAsync(actorId, force, ct)` — enriches/refreshes a single actor under a per-actor `SemaphoreSlim` lock; when `force == true` and `ExternalId` is null, also tries TMDB name search.
- `TryEnsureEnrichedAsync(actorId, ct)` — called automatically by `GET /api/Actors/{id}`; fast-exits if already enriched (`LastEnrichedAt != null`) or non-TMDB, otherwise runs enrichment with an **8-second timeout** and swallows external API failures so the actor page always loads.

**Actor field merge priority:**
- `FullBio`: TMDB `biography` -> Wikipedia `extract`
- `ShortBio`: sentence-aware truncation of `FullBio` (<= 300 chars) -> Wikipedia/Wikidata `description`
- `Nationality`: Wikidata `P27` -> country parsed from TMDB `place_of_birth`
- `BirthDate`: TMDB `birthday` -> Wikidata `P569`
- `StartOfCareer`: Wikidata `P2031` -> earliest credit in TMDB `combined_credits`
- `EndOfCareer`: Wikidata `P2032` -> TMDB `deathday` -> Wikidata `P570` (`null` if alive & active)
- `ActorImageUrl`: TMDB `profile_path` -> Wikipedia `thumbnail.source`

---

## 5. API Endpoints & JSON Reference

All endpoints under `/api/import/*` require an Admin JWT (`Authorization: Bearer <token>`, `[Authorize(Roles = "Admin")]`).

### Summary Table

| Method | Route | Purpose |
|---|---|---|
| `POST` | `/api/import/movies` | Batch import movies (Archive.org + TMDB) |
| `POST` | `/api/import/movies/single` | Import 1 movie by Archive.org URL/ID (+ optional `tmdbId`) |
| `POST` | `/api/import/cartoons` | Batch import cartoons with anime reclassification stats |
| `POST` | `/api/import/cartoons/single` | Import 1 cartoon by Archive.org URL/ID (+ optional `tmdbId`) |
| `POST` | `/api/import/anime` | Batch import anime (Archive.org + AniList) |
| `POST` | `/api/import/anime/single` | Import 1 anime by Archive.org URL/ID (+ optional `aniListId`) |
| `POST` | `/api/import/series` | Batch import multi-episode series (Archive.org + TMDB TV) |
| `POST` | `/api/import/series/single` | Import 1 series or append a season/episodes to an existing series |
| `POST` | `/api/import/youtube/search` | Batch import embeddable videos from YouTube search (101 quota units/batch) |
| `POST` | `/api/import/youtube/playlist` | Batch import embeddable videos from a YouTube playlist (2 quota units/batch) |
| `POST` | `/api/import/youtube/single` | Import 1 YouTube video by URL or 11-char ID (1 quota unit) |
| `POST` | `/api/import/actors/enrich` | Batch enrich TMDB actors (TMDB + Wikidata + Wikipedia) |
| `POST` | `/api/import/actors/{id}/enrich` | Enrich / force-refresh 1 actor by `Guid` |
| `GET` | `/api/Admin/media/unverified` | Paginated admin moderation queue with full `MediaItem` details & `CountsByType` |
| `POST` | `/api/Admin/media/verify` | Bulk approve selected media items (`IsVerified = true`) |
| `PATCH` | `/api/Admin/media/{id}/verify` | Single-item approve or unverify (`?isVerified=true\|false`) |
| `POST` | `/api/Admin/media/bulk-delete` | Bulk delete selected unverified media items (`?onlyUnverified=true`) |
| `GET` | `/api/Actors/{id}` *(public)* | Automatically triggers lazy enrichment on first visit if `LastEnrichedAt == null` |

---

### 5.1 Batch Movies — `POST /api/import/movies`

**Query Parameters:**
- `count` (`int`, default `20`, range `1..200`)
- `page` (`int`, default `1`, min `1`)
- `requireTmdb` (`bool`, default `true`) — skip items that have no TMDB match
- `sortBy` (`string`, default `"downloads"`, allowed: `"downloads"`, `"date"`)

**Response (`200 OK`):**
```json
{
  "message": "Imported 14 films (skipped: 6, failed: 0).",
  "sortBy": "downloads",
  "summary": {
    "added": 14,
    "skipped": 6,
    "failed": 0,
    "classifiedAsAnime": 0
  }
}
```

---

### 5.2 Single Movie — `POST /api/import/movies/single`

**Request Body:**
```json
{
  "archiveIdentifier": "https://archive.org/details/night_of_the_living_dead",
  "tmdbId": null,
  "markAsVerified": true
}
```
*(Both full URLs and plain IDs like `"night_of_the_living_dead"` are accepted. Pass `tmdbId` only to override auto-matching.)*

**Response (`201 Created`):**
```json
{
  "message": "The movie 'Night of the Living Dead' has been successfully imported.",
  "mediaItemId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Night of the Living Dead",
  "mediaType": "Movie",
  "tmdbMatched": true
}
```

**Possible Error Responses:**
- `400 Bad Request`: `{ "message": "Empty archiveIdentifier." }`
- `404 Not Found`: `{ "message": "'...' was not found on archive.org, or it does not contain an .mp4 file." }` or `{ "message": "Movie with TMDB ID ... not found." }`
- `409 Conflict`: `{ "message": "The item '...' is already in the database." }`

---

### 5.3 Batch Cartoons — `POST /api/import/cartoons`

**Query Parameters:**
- `count` (`int`, default `20`, range `1..200`)
- `page` (`int`, default `1`, min `1`)
- `collection` (`string?`, default `"animationandcartoons"`, e.g. `"classic_cartoons"`)
- `topic` (`string?`, default `null`, optional Archive.org `subject` filter)
- `requireTmdb` (`bool`, default `true`)
- `sortBy` (`string`, default `"downloads"`, allowed: `"downloads"`, `"date"`)

**Response (`200 OK`):**
```json
{
  "message": "Imported 10 items (8 cartoons, classified as anime: 2, skipped: 10, failed: 0).",
  "sortBy": "downloads",
  "summary": {
    "added": 10,
    "cartoons": 8,
    "classifiedAsAnime": 2,
    "skipped": 10,
    "failed": 0
  }
}
```

---

### 5.4 Single Cartoon — `POST /api/import/cartoons/single`

**Request Body:**
```json
{
  "archiveIdentifier": "steamboat_willie_1928",
  "tmdbId": null,
  "markAsVerified": true
}
```
*(Guarantees `defaultType = Cartoon` even if TMDB returns no match; still auto-classifies Japanese animation as `Anime`.)*

**Response (`201 Created`):**
```json
{
  "message": "The cartoon 'Steamboat Willie' has been successfully imported.",
  "mediaItemId": "8c12e4b0-1a23-4c56-9d78-0f1234567890",
  "title": "Steamboat Willie",
  "mediaType": "Cartoon",
  "tmdbMatched": true
}
```

---

### 5.5 Batch Anime — `POST /api/import/anime`

**Query Parameters:**
- `count` (`int`, default `15`, range `1..30` — capped to respect AniList rate limits)
- `page` (`int`, default `1`, min `1`)
- `collection` (`string?`, default `null`, e.g. `"anime"`)
- `topic` (`string?`, default `"anime"`)
- `requireAniList` (`bool`, default `true`)
- `sortBy` (`string`, default `"downloads"`, allowed: `"downloads"`, `"date"`)

**Response (`200 OK`):**
```json
{
  "message": "Imported 6 anime (skipped: 9, failed: 0).",
  "sortBy": "downloads",
  "summary": {
    "added": 6,
    "skipped": 9,
    "failed": 0
  }
}
```

---

### 5.6 Single Anime — `POST /api/import/anime/single`

**Request Body:**
```json
{
  "archiveIdentifier": "https://archive.org/details/example-anime-item",
  "aniListId": null,
  "markAsVerified": true
}
```
*(To find an `aniListId` manually, copy the number from `https://anilist.co/anime/{id}/...`.)*

**Response (`201 Created`, or `200 OK` when appending episodes to an existing episodic anime):**
```json
{
  "message": "The anime 'Angel's Egg' has been successfully imported.",
  "mediaItemId": "2d4e6f80-9a1b-4c3d-8e5f-123456789abc",
  "title": "Angel's Egg",
  "aniListMatched": true,
  "aniListId": 885,
  "isEpisodic": false,
  "episodesAdded": 0
}
```

---

### 5.7 Batch Series — `POST /api/import/series`

**Query Parameters:**
- `count` (`int`, default `10`, range `1..30`)
- `page` (`int`, default `1`, min `1`)
- `collection` (`string?`, default `"classic_tv"`, e.g. `"television"`)
- `topic` (`string?`, default `null`)
- `minEpisodes` (`int`, default `2`, min `1` — filters out single-file clips/commercials)
- `requireTmdb` (`bool`, default `true`)
- `sortBy` (`string`, default `"downloads"`, allowed: `"downloads"`, `"date"`)

**Response (`200 OK`):**
```json
{
  "message": "Series batch finished: 3 added, 1 updated, 42 episodes added (skipped: 6, failed: 0).",
  "sortBy": "downloads",
  "summary": {
    "seriesProcessed": 10,
    "seriesAdded": 3,
    "seriesUpdated": 1,
    "episodesAdded": 42,
    "skipped": 6,
    "failed": 0
  }
}
```

---

### 5.8 Single Series (or Add Season) — `POST /api/import/series/single`

**Request Body:**
```json
{
  "archiveIdentifier": "https://archive.org/details/sherlock-holmes-1954-season-1",
  "tmdbTvId": null,
  "defaultSeasonNumber": 1,
  "mediaTypeOverride": null,
  "markAsVerified": true
}
```
- `defaultSeasonNumber`: season number used when `.mp4` filenames only include episode numbers (e.g. `Ep01.mp4`) without `S01`.
- `mediaTypeOverride`: optional `"Series"`, `"Cartoon"`, or `"Anime"` (if `null`, auto-detected via TMDB genres/countries/tags).

**Response (`201 Created` for a new series, or `200 OK` when appending a season/episodes to an existing series):**
```json
{
  "message": "Series 'Sherlock Holmes' has been imported (1 season(s) created, 12 episode(s) added, 0 skipped).",
  "mediaItemId": "7a8b9c0d-1e2f-4a3b-9c8d-7e6f5a4b3c2d",
  "title": "Sherlock Holmes",
  "mediaType": "Series",
  "createdNewSeries": true,
  "tmdbMatched": true,
  "tmdbTvId": 4321,
  "seasonsCreated": 1,
  "episodesAdded": 12,
  "episodesSkipped": 0
}
```

---

### 5.9 Batch Actor Enrichment — `POST /api/import/actors/enrich`

**Query Parameters:**
- `count` (`int`, default `50`, range `1..100`)
- `onlyMissing` (`bool`, default `true` — only actors with `LastEnrichedAt == null`; set `false` to re-enrich existing actors)

**Response (`200 OK`):**
```json
{
  "message": "Enriched 44 of 50 actors (skipped: 6, failed: 0, remaining: 112).",
  "summary": {
    "processed": 50,
    "updated": 44,
    "skipped": 6,
    "failed": 0,
    "remaining": 112
  }
}
```

---

### 5.10 Single Actor Enrichment — `POST /api/import/actors/{id}/enrich`

**Route / Query Parameters:**
- `id` (`Guid`, required) — `Actor.Id` from the database
- `force` (`bool`, default `true`) — overwrites fields with fresh non-null external data and allows TMDB name lookup if `ExternalId` is missing

**Response (`200 OK`):**
```json
{
  "message": "Actor 'Duane Jones' has been enriched.",
  "actorId": "5e6f7a8b-9c0d-4e1f-8a2b-3c4d5e6f7a8b",
  "name": "Duane Jones",
  "updated": true,
  "tmdbMatched": true,
  "wikidataMatched": true
}
```

**Possible Error Responses:**
- `404 Not Found`: `{ "message": "Actor with ID '...' not found." }`
- `502 Bad Gateway`: `{ "message": "Failed to fetch TMDB data for '...'." }` (transient TMDB failure; `LastEnrichedAt` is NOT set so it can be retried)

---

### 5.11 YouTube Data API v3 Import

> **Frontend Player Note:** YouTube items store `https://www.youtube.com/embed/{videoId}` in `HlsPlaylistUrl`. On the watch page, render a responsive `<iframe>` (or `videojs-youtube`) when `hlsPlaylistUrl` points to `youtube.com/embed/`.

#### Batch Search — `POST /api/import/youtube/search`
**Query Parameters:**
- `query` (`string`, default `"full movie public domain"`)
- `count` (`int`, default `15`, range `1..50`)
- `mediaType` (`string`, default `"Movie"`, allowed: `"Movie"`, `"Trailer"`, `"Interview"`, `"Cartoon"`, `"Anime"`)
- `duration` (`string`, default `"long"`, allowed: `"any"`, `"short"`, `"medium"`, `"long"`)
- `license` (`string`, default `"any"`, allowed: `"any"`, `"creativeCommon"`, `"youtube"`)
- `channelId` (`string?`, optional YouTube channel ID)
- `requireTmdb` (`bool?`, defaults to `true` for `Movie`/`Cartoon`/`Anime`, `false` for `Trailer`/`Interview`)
- `skipCompilations` (`bool?`, defaults to `true` for `Movie`/`Cartoon`/`Anime`, `false` for `Trailer`/`Interview` — skips YouTube compilation/marathon/best-moments videos)
- `pageToken` (`string?`, returned in previous response for pagination)

#### Batch Playlist — `POST /api/import/youtube/playlist` *(2 quota units/call)*
**Query Parameters:**
- `playlistId` (`string`, required — full playlist URL or raw `PL...` ID)
- `count` (`int`, default `20`, range `1..50`)
- `mediaType` (`string`, default `"Movie"`)
- `requireTmdb` (`bool?`, optional)
- `skipCompilations` (`bool?`, defaults to `true` for `Movie`/`Cartoon`/`Anime`)
- `pageToken` (`string?`, optional)

**Response (`200 OK` for search & playlist):**
```json
{
  "message": "Imported 8 YouTube item(s) (skipped: 7 [compilations: 4, duplicates: 1, noTmdbMatch: 2], failed: 0).",
  "nextPageToken": "CA8QAA",
  "summary": {
    "added": 8,
    "classifiedAsAnime": 0,
    "skipped": 7,
    "skippedCompilations": 4,
    "skippedDuplicates": 1,
    "skippedNoTmdbMatch": 2,
    "failed": 0
  }
}
```

#### Single Video — `POST /api/import/youtube/single` *(1 quota unit/call)*
**Request Body:**
```json
{
  "videoUrlOrId": "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
  "mediaType": "Movie",
  "tmdbId": null,
  "markAsVerified": true
}
```

**Response (`201 Created`):**
```json
{
  "message": "YouTube movie 'Night of the Living Dead' has been successfully imported.",
  "mediaItemId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Night of the Living Dead",
  "mediaType": "Movie",
  "videoId": "dQw4w9WgXcQ",
  "embedUrl": "https://www.youtube.com/embed/dQw4w9WgXcQ",
  "tmdbMatched": true
}
```

---

### 5.12 Media Verification Queue (`/api/Admin/media/*`)

Batch-imported media enters with `IsVerified = false` and is hidden from non-admin `GET /api/Media` responses until approved.

- `GET /api/Admin/media/unverified?search=...&type=Movie&page=1&pageSize=20` — returns `{ items, totalCount, page, pageSize, countsByType }` where each item includes all `MediaItem` fields, computed `sourceUrl`, `genres`, `actors`, and ordered `seasons` / `episodes`.
- `POST /api/Admin/media/verify` — body `{ "mediaItemIds": ["..."] }`, bulk-sets `IsVerified = true`.
- `PATCH /api/Admin/media/{id}/verify?isVerified=true` — approves or unverifies a single item.
- `POST /api/Admin/media/bulk-delete?onlyUnverified=true` — body `{ "mediaItemIds": ["..."] }`, bulk-deletes selected unverified items (skips already-verified items by default for safety).

---

## 6. Setup & Quick Testing Checklist for Developers

1. **Configure API secrets** (TMDB is required for Movies/Cartoons/Series/Actor enrichment; YouTube key is required only for `/api/import/youtube/*`; Archive.org, AniList, Wikidata, and Wikipedia need no keys):
   ```powershell
   cd backend
   dotnet user-secrets set "Tmdb:ReadAccessToken" "<YOUR_TMDB_V4_READ_ACCESS_TOKEN>"
   dotnet user-secrets set "YouTube:ApiKey" "<YOUR_YOUTUBE_DATA_API_V3_KEY>"
   ```
2. **Start database & backend** (`docker compose up -d`, then run `backend` — EF Core migrations including `AddActorLastEnrichedAt` apply automatically on startup).
3. **Authenticate in Swagger** as Admin (`POST /api/Auth/login` -> click **Authorize** -> paste JWT).
4. **Recommended test flow:**
   - Import a batch of movies (`POST /api/import/movies?count=10`) or cartoons (`POST /api/import/cartoons?count=10`).
   - Import anime (`POST /api/import/anime?count=5`) — verify Japanese voice actors already have bios and `Roles: ["VoiceActor"]`.
   - Import a series (`POST /api/import/series?count=5` or `POST /api/import/series/single`) — verify `GET /api/Media/{id}` returns `hasSeasons: true`, `GET /api/Seasons?mediaItemId={id}`, and `GET /api/Episodes?seasonId={seasonId}`.
   - Open an imported movie actor via `GET /api/Actors/{id}` to test lazy enrichment, or run `POST /api/import/actors/enrich?count=20`.

