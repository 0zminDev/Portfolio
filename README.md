# 0zmindev-portfolio

A full-stack replica of the [0zmin.dev](https://claude.ai/design) portfolio site design: a dark, orange-accented, Swiss/brutalist-styled personal site with a home page, resume, projects, blog (with likes and threaded comments), and a repo-backed blog admin panel — bilingual (EN/PL).

- **Backend:** ASP.NET Core 10 Web API, EF Core + SQLite, xUnit tests
- **Frontend:** Angular 21 with Server-Side Rendering (`@angular/ssr`), Vitest unit tests
- **Infra:** Dockerfiles for both services, `docker-compose.yml`, GitHub Actions CI/CD

## Project structure

```
0zminddev-portfolio/
├── backend/
│   ├── src/Portfolio.Domain/    # Entities & DTOs
│   ├── src/Portfolio.Api/       # Controllers, EF Core DbContext, seed data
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
# → http://localhost:5289, seeds a local SQLite DB on first run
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
docker compose up --build
# frontend → http://localhost:4000, backend → http://localhost:5289
```

## Testing

```bash
# Backend — xUnit (service-layer + WebApplicationFactory integration tests)
cd backend && dotnet test

# Frontend — Vitest via the Angular CLI
cd frontend && npm test
```

## SSR notes

- The Angular server renders every route per-request (`RenderMode.Server`), fetching live data from the API on each navigation rather than baking content in at build time — the blog's like counts and comments are mutable.
- `API_BASE_URL` (env var, see `app.config.server.ts`) controls where **server-side** renders fetch data. The **browser** always calls same-origin `/api/...`, which the Express SSR server (`server.ts`) proxies to the backend — so the client never needs to know the backend's address, and no CORS config is required in production.
- `NG_ALLOWED_HOSTS` must be set to the hostname the app is served on (Angular's SSR request validation rejects unrecognized `Host` headers as an SSRF guard). `docker-compose.yml` sets this to `localhost`; adjust it to your real domain when deploying.

## Scoping notes

This is a faithful replica of the design's layout, copy, color system, typography, and interactive behavior (language toggle, likes, comments, project filtering), built as real working software rather than a static mockup. Two things were intentionally simplified from the original interactive prototype:

- **Hero visual:** the default ASCII-donut animation is reimplemented (client-side, same rendering algorithm); the prototype's alternate hero visuals (3D cube, terrain, GC-heap, Monte-Carlo canvases) and the donut's drag/fling/shatter physics were not ported.
- **Admin page:** the blog editor UI matches the design pixel-for-pixel and lists real published posts from the API, but the markdown editor and GitHub-sync panel are presentational (as they are in the source design) rather than a working GitHub integration.
