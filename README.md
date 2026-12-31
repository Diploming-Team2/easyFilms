# Team2-diploming-work

Diploming work for ITStep School. This project is a copy of Netflix.

install video.js here:
https://videojs.org/docs/guides/installation/react?template=vite&media=hls

This is for custom shadcn buttons and other stuff:
Build your custom preset on https://ui.shadcn.com/create?command=init&base=base&template=vite
Then copy and run the command from ui.shadcn.com.

## Local development (database and cache)

Requirements:
- Docker Desktop (Windows/macOS) or Docker Engine with Compose v2 (Linux)

Start:
1. `cp .env.example .env`
2. Edit .env and set your own admin, password, db
3. `docker compose up -d`

Check:
- `docker compose ps`
Both services should show `(healthy)` in the STATUS column.

Backend connection string:
`Host=localhost;Port=5432;Database=<DB_NAME>;Username=<DB_ADMIN>;Password=<DB_PASSWORD>`

## Configuration & Secrets

Never commit real secrets or API keys.
- **Local development:** store backend secrets in `backend/appsettings.Development.json` (gitignored) or `.NET User Secrets` (`dotnet user-secrets set ...`), and frontend env vars in `frontend/.env.local`.
- **AWS ECS / Docker (`test` & `prod`):** pass backend keys via AWS Secrets Manager / task definition environment variables using double underscores (`Section__Key`).

### Backend (`backend/`)

| Config Key (JSON / User Secrets)      | Env Variable (Docker / AWS ECS)        | Secret | Required                              | Default (`appsettings.json`) | Purpose                                                                                               |
| ------------------------------------- | -------------------------------------- | ------ | ------------------------------------- | ---------------------------- | ----------------------------------------------------------------------------------------------------- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Yes    | Yes                                   | —                            | PostgreSQL connection string (`AppDbContext`)                                                         |
| `Jwt:Key`                             | `Jwt__Key`                             | Yes    | Yes                                   | —                            | HMAC-SHA256 signing key (at least 32 characters) for JWT auth                                         |
| `Jwt:Issuer`                          | `Jwt__Issuer`                          | No     | No                                    | `easyFilms`                  | JWT `iss` claim                                                                                       |
| `Jwt:Audience`                        | `Jwt__Audience`                        | No     | No                                    | `easyFilms`                  | JWT `aud` claim                                                                                       |
| `Jwt:ExpiresMinutes`                  | `Jwt__ExpiresMinutes`                  | No     | No                                    | `60`                         | Standard JWT lifetime in minutes                                                                      |
| `Jwt:RememberMeDays`                  | `Jwt__RememberMeDays`                  | No     | No                                    | `30`                         | Extended JWT lifetime in days when "Remember me" is enabled                                           |
| `Frontend:Url`                        | `Frontend__Url`                        | No     | Yes (`test`/`prod`)                   | `http://localhost:5173`      | Frontend base URL for email confirmation & password reset links (`SesEmailService`)                   |
| `Google:ClientId`                     | `Google__ClientId`                     | No     | For Google login                      | Set in `appsettings.json`    | Google OAuth 2.0 Client ID (`GoogleAuthService`)                                                      |
| `Google:ClientSecret`                 | `Google__ClientSecret`                 | Yes    | For Google login                      | —                            | Google OAuth 2.0 Client Secret (`GoogleAuthService`)                                                  |
| `Ses:FromEmail`                       | `Ses__FromEmail`                       | No     | Outside `Development`                 | —                            | Verified Amazon SES sender address (`SesEmailService`; in `Development`, links are logged to console) |
| `Ses:Region`                          | `Ses__Region`                          | No     | No                                    | `eu-central-1`               | AWS region for Amazon SES                                                                             |
| `AdminSeed:Email`                     | `AdminSeed__Email`                     | No     | No                                    | —                            | Initial admin email seeded on startup if missing (`DbSeeder`)                                         |
| `AdminSeed:Password`                  | `AdminSeed__Password`                  | Yes    | With `AdminSeed:Email`                | —                            | Initial admin password seeded on startup (`DbSeeder`)                                                 |
| `Tmdb:ReadAccessToken`                | `Tmdb__ReadAccessToken`                | Yes    | For content import / actor enrichment | —                            | TMDB API v4 Bearer Read Access Token (`TmdbService`)                                                  |
| `YouTube:ApiKey`                      | `YouTube__ApiKey`                      | Yes    | For YouTube import                    | —                            | YouTube Data API v3 key (`YouTubeService`; `/api/import/youtube/*` returns `503` if unset)            |

> **No API key required:** Archive.org, AniList GraphQL v2, Wikidata SPARQL, and Wikipedia REST API work without keys.

**Quick local setup with .NET User Secrets:**
```bash
cd backend
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=<DB_NAME>;Username=<DB_ADMIN>;Password=<DB_PASSWORD>"
dotnet user-secrets set "Jwt:Key" "<AT_LEAST_32_CHARS_SECRET>"
dotnet user-secrets set "Google:ClientSecret" "<GOOGLE_CLIENT_SECRET>"
dotnet user-secrets set "Tmdb:ReadAccessToken" "<TMDB_READ_ACCESS_TOKEN>"
dotnet user-secrets set "YouTube:ApiKey" "<YOUTUBE_DATA_API_V3_KEY>"
```

### Frontend (`frontend/`)

| Env Variable            | Secret | Required         | Default (`frontend/.env.example`) | Purpose                                                                                       |
| ----------------------- | ------ | ---------------- | --------------------------------- | --------------------------------------------------------------------------------------------- |
| `VITE_GOOGLE_CLIENT_ID` | No     | For Google login | Set in `frontend/.env.example`    | Google Identity Services Client ID (`GoogleButton.tsx`); must match backend `Google:ClientId` |

### Local Docker Compose (`.env`)

| Env Variable  | Secret | Required     | Purpose                                        |
| ------------- | ------ | ------------ | ---------------------------------------------- |
| `DB_ADMIN`    | No     | Local Docker | PostgreSQL superuser username (`compose.yaml`) |
| `DB_PASSWORD` | Yes    | Local Docker | PostgreSQL password (`compose.yaml`)           |
| `DB_NAME`     | No     | Local Docker | PostgreSQL database name (`compose.yaml`)      |

## Branches and deployment

| Branch      | Purpose                | Who pushes  |
| ----------- | ---------------------- | ----------- |
| `develop`   | development            | whole team  |
| `candidate` | test environment       | DevOps only |
| `main`      | production environment | DevOps only |

**How code reaches test and production:**
1. The team pushes to `develop`.
2. DevOps promotes `develop` to `candidate`: images are built once, scanned with Trivy and deployed to the test environment.
3. After testing and manual approval, the same code is deployed to production from the `main` branch.

> Do not push directly to `candidate` or `main`.