# 0zmindev-portfolio

A full-stack replica of the [0zmin.dev](https://claude.ai/design) portfolio site design: a dark, orange-accented, Swiss/brutalist-styled personal site with a home page, resume, projects, a git-backed blog (with likes and threaded comments), and a real GitHub-authenticated blog admin — bilingual (EN/PL).

- **Backend:** ASP.NET Core 10 Web API, EF Core + SQLite, GitHub OAuth, xUnit tests
- **Frontend:** Angular 21 with Server-Side Rendering (`@angular/ssr`), Vitest unit tests
- **Infra:** Dockerfiles for both services, `docker-compose.yml`, GitHub Actions CI/CD

## Data sources

- **Projects** are fetched live from the GitHub REST API (`github.com/0zminDev`'s public, non-fork, non-archived repos) — see [`GitHubProjectsService`](backend/src/Portfolio.Api/GitHub/GitHubProjectsService.cs).
- **Blog posts** are read from markdown files in a separate GitHub repo — `0zminDev/blog`, path `content/posts/*.md` — the design's own "the repo is the CMS" concept, made real. See [`GitHubBlogService`](backend/src/Portfolio.Api/GitHub/GitHubBlogService.cs). That repo doesn't exist yet; until you create it, the blog list is just empty (not an error).
- **Likes and comments** are the one thing that can't live in git — they're stored in SQLite, keyed by the post's slug (filename), alongside GitHub's own content.
- **Resume** has no seed data — the `/api/resume` tables start empty; add real content directly via the database.
- Both GitHub-backed services cache results in-memory for 10 minutes and fall back to the last successful result if a GitHub call fails, rather than erroring.

### Blog post format

Each file at `content/posts/<slug>.md` in the blog repo:

```markdown
---
title: Why I'm writing a game engine in Rust
date: 2026-06-14
tags: [gamedev, rust]
excerpt: optional short summary — falls back to the first ~160 characters of the body
---
Markdown body starts here.
```

## Admin: publishing posts

`/admin` is a real GitHub-authenticated editor, not a mockup:

1. **Sign in with GitHub** — only the account matching `GitHub:Username` (`0zminDev`) can actually publish; anyone else who signs in gets 403s on write actions. Requires a GitHub OAuth App:
   - Create one at [github.com/settings/developers](https://github.com/settings/developers) → "New OAuth App"
   - Homepage URL: `http://localhost:4000` (or your real domain)
   - Authorization callback URL: `http://localhost:4000/api/auth/github/callback`
   - Set `GITHUB_OAUTH_CLIENT_ID` / `GITHUB_OAUTH_CLIENT_SECRET` (env vars, or `GitHubOAuth:ClientId` / `GitHubOAuth:ClientSecret` in config) — see `.env.example`
2. **Publish** commits the markdown file directly to `0zminDev/blog` using *your own* GitHub OAuth token (requested with the `public_repo` scope) — not a separately configured service credential. This means the blog repo must exist before you can publish to it (creating a file needs a repo with at least one commit already).
3. Without OAuth configured, the app still starts and serves all public content fine — only the login flow itself won't work (a startup warning is logged).

## Project structure

```
0zminddev-portfolio/
├── backend/
│   ├── src/Portfolio.Domain/    # Entities & DTOs
│   ├── src/Portfolio.Api/       # Controllers, EF Core DbContext, GitHub client, OAuth
│   └── tests/Portfolio.Api.Tests/
├── frontend/
│   └── src/app/
│       ├── core/                # i18n, API services, models, config
│       ├── layout/               # Nav bar, footer
│       ├── shared/                # ASCII-donut hero visual (with drag/fling/shatter physics)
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

By default the GitHub client runs unauthenticated (60 requests/hour, shared across everyone on your network — fine for local dev). To raise that to 5,000/hour, and/or enable admin login:

```bash
export GITHUB_TOKEN=ghp_your_token_here                # optional, read-only, no scopes needed
export GITHUB_OAUTH_CLIENT_ID=your_oauth_app_client_id # optional, needed for /admin login
export GITHUB_OAUTH_CLIENT_SECRET=your_oauth_app_secret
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
cp .env.example .env   # optionally fill in GITHUB_TOKEN / GITHUB_OAUTH_CLIENT_ID / GITHUB_OAUTH_CLIENT_SECRET
docker compose up --build
# frontend → http://localhost:4000, backend → http://localhost:5289
```

## Testing

```bash
# Backend — xUnit (service-layer, GitHub client, OAuth/authorization, and
# WebApplicationFactory integration tests; GitHub API calls are stubbed and
# a header-driven test auth handler stands in for real OAuth, so tests never
# hit the network or need a live OAuth App)
cd backend && dotnet test

# Frontend — Vitest via the Angular CLI
cd frontend && npm test
```

## SSR notes

- The Angular server renders every route per-request (`RenderMode.Server`), fetching live data from the API on each navigation rather than baking content in at build time.
- `API_BASE_URL` (env var, see `app.config.server.ts`) controls where **server-side** renders fetch data. The **browser** always calls same-origin `/api/...`, which the Express SSR server (`server.ts`) proxies to the backend — so the client never needs to know the backend's address, and no CORS config is required in production. The proxy also relays 3xx responses and cookies untouched (`redirect: 'manual'`), which the GitHub OAuth login/callback flow depends on.
- The backend trusts `X-Forwarded-Host`/`X-Forwarded-Proto` from that proxy (`ForwardedHeadersMiddleware`) so the OAuth `redirect_uri` it builds points at the public-facing frontend address rather than its own — otherwise GitHub would redirect users back to an address only reachable from inside the backend's own network.
- `NG_ALLOWED_HOSTS` must be set to the hostname the app is served on (Angular's SSR request validation rejects unrecognized `Host` headers as an SSRF guard). `docker-compose.yml` sets this to `localhost`; adjust it to your real domain when deploying.
- The admin session check is client-side only — SSR has no browser cookie to forward, so a server-rendered `/admin` always shows the signed-out state first and swaps to the real one after hydration re-checks the session. Fine for a low-traffic, owner-only page.

## Scoping notes

This is a faithful replica of the design's layout, copy, color system, typography, and interactive behavior — including things intentionally left out of a first pass and since built out for real: the donut's full drag/fling/wall-bounce/shatter/respawn physics, and a working GitHub-authenticated publish flow for the blog (matching the design's own "the repo is the CMS" concept). What's still simplified from the original interactive prototype:

- **Hero visual:** the default ASCII-donut animation (with its full interaction physics) is reimplemented; the prototype's *alternate* hero visuals (3D cube, terrain, GC-heap, Monte-Carlo canvases) were not ported — only the default (`ascii-donut`) is wired up.
- **Projects page filters:** the design's RUST/C#/GO filter buttons were hardcoded to its fictional project set; here they're derived dynamically from whatever languages your real repos actually use.
- **Drafts:** the admin UI's design showed a "drafts" tab; publishing here always commits directly (no draft/PR workflow) — every post you save goes straight to the configured branch.
