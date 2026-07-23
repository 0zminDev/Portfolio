# 0zmindev-portfolio

A full-stack replica of the [0zmin.dev](https://claude.ai/design) portfolio site design: a dark, orange-accented, Swiss/brutalist-styled personal site with a home page, resume, projects, blog (with likes and threaded comments), and a repo-backed blog admin panel — bilingual (EN/PL).

- **Backend:** ASP.NET Core 10 Web API, EF Core + SQLite, xUnit tests
- **Frontend:** Angular 21 with Server-Side Rendering (`@angular/ssr`), Vitest unit tests
- **Infra:** Dockerfiles for both services, `docker-compose.yml`, GitHub Actions CI/CD

## Data sources

- **Projects** are fetched live from the GitHub REST API (`github.com/0zminDev`'s public, non-fork, non-archived repos), not seeded — see [`GitHubProjectsService`](backend/src/Portfolio.Api/GitHub/GitHubProjectsService.cs). Results are cached in-memory for 10 minutes; if a GitHub call fails, the last successful result is served instead of an error.
- **Blog posts and resume** start empty — there's no seed data for them. Add real content directly via the database (or build out the admin panel into a real write path; today it's a presentational mockup matching the source design). The API and frontend both handle empty collections gracefully.

## Project structure

```
0zminddev-portfolio/
├── backend/
│   ├── src/Portfolio.Domain/    # Entities & DTOs
│   ├── src/Portfolio.Api/       # Controllers, EF Core DbContext, GitHub client
│   └── tests/Portfolio.Api.Tests/
├── frontend/
│   └── src/app/
│       ├── core/                # i18n, API services, models, config
│       ├── layout/               # Nav bar, footer
│       ├── shared/                # ASCII-donut hero visual
│       └── pages/                # home, resume, projects, blog, blog-post, admin
├── docker-compose.yml
└── .github/workflows/           # ci.yml (build+test), cd.yml (publish images)
```

## Running locally

### Backend

```bash
cd backend
dotnet run --project src/Portfolio.Api
# → http://localhost:5289, creates a local SQLite DB on first run (empty except live GitHub projects)
```

By default the GitHub client runs unauthenticated (60 requests/hour, shared across everyone on your network — fine for local dev). To raise that to 5,000/hour, set a token before running:

```bash
export GITHUB_TOKEN=ghp_your_token_here   # no scopes needed, only reads public data
dotnet run --project src/Portfolio.Api
```

### Frontend

```bash
cd frontend
npm install
npm start   # ng serve, proxies /api to http://localhost:5289 (see proxy.conf.json)
# → http://localhost:4200
```

### Full stack via Docker

```bash
cp .env.example .env   # optionally fill in GITHUB_TOKEN
docker compose up --build
# frontend → http://localhost:4000, backend → http://localhost:5289
```

## Testing

```bash
# Backend — xUnit (service-layer, GitHub client, and WebApplicationFactory integration tests;
# GitHub API calls are stubbed, so tests never hit the real network)
cd backend && dotnet test

# Frontend — Vitest via the Angular CLI
cd frontend && npm test
```

## SSR notes

- The Angular server renders every route per-request (`RenderMode.Server`), fetching live data from the API on each navigation rather than baking content in at build time — the blog's like counts and comments (and now the GitHub-sourced project list) are all mutable/live.
- `API_BASE_URL` (env var, see `app.config.server.ts`) controls where **server-side** renders fetch data. The **browser** always calls same-origin `/api/...`, which the Express SSR server (`server.ts`) proxies to the backend — so the client never needs to know the backend's address, and no CORS config is required in production.
- `NG_ALLOWED_HOSTS` must be set to the hostname the app is served on (Angular's SSR request validation rejects unrecognized `Host` headers as an SSRF guard). `docker-compose.yml` sets this to `localhost`; adjust it to your real domain when deploying.

## Scoping notes

This is a faithful replica of the design's layout, copy, color system, typography, and interactive behavior (language toggle, likes, comments, project filtering), built as real working software rather than a static mockup. A few things were intentionally simplified from the original interactive prototype:

- **Hero visual:** the default ASCII-donut animation is reimplemented (client-side, same rendering algorithm); the prototype's alternate hero visuals (3D cube, terrain, GC-heap, Monte-Carlo canvases) and the donut's drag/fling/shatter physics were not ported.
- **Admin page:** the blog editor UI matches the design pixel-for-pixel and lists real published posts from the API, but the markdown editor and GitHub-sync panel are presentational (as they are in the source design) rather than a working GitHub integration.
- **Projects page filters:** the design's RUST/C#/GO filter buttons were hardcoded to its fictional project set; here they're derived dynamically from whatever languages your real repos actually use.
