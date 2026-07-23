import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express from 'express';
import { join } from 'node:path';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
const angularApp = new AngularNodeAppEngine();

// The browser always calls same-origin `/api/...`; this proxies those calls
// to the backend so the client never needs to know its address (and no CORS
// config is required in production). SSR-time HttpClient calls skip this
// entirely — they use API_BASE_URL directly (see app.config.server.ts).
const apiTarget = process.env['API_BASE_URL'] ?? 'http://localhost:5289/api';

const HOP_BY_HOP_REQUEST_HEADERS = new Set(['host', 'connection', 'content-length']);
const SUPPRESSED_RESPONSE_HEADERS = new Set(['content-encoding', 'transfer-encoding', 'set-cookie']);

app.use('/api', async (req, res) => {
  const targetUrl = `${apiTarget}${req.url}`;
  const hasBody = !['GET', 'HEAD'].includes(req.method);

  // Forward the incoming request's headers (notably `cookie`, for the admin
  // session) rather than a hardcoded subset, and let the browser see 3xx
  // responses itself — required for the GitHub OAuth login/callback
  // redirects to work through this same-origin proxy.
  const headers = new Headers();
  for (const [key, value] of Object.entries(req.headers)) {
    if (!value || HOP_BY_HOP_REQUEST_HEADERS.has(key.toLowerCase())) {
      continue;
    }
    headers.set(key, Array.isArray(value) ? value.join(', ') : value);
  }

  // Tell the backend what address the browser actually used, so the GitHub
  // OAuth handler builds its redirect_uri against the public-facing frontend
  // rather than the backend's own (often internal-only) address. The backend
  // must opt in via ForwardedHeadersMiddleware for this to take effect.
  headers.set('x-forwarded-host', req.headers.host ?? '');
  headers.set('x-forwarded-proto', req.protocol);

  try {
    const upstream = await fetch(targetUrl, {
      method: req.method,
      headers,
      body: hasBody ? (req as unknown as BodyInit) : undefined,
      duplex: hasBody ? 'half' : undefined,
      redirect: 'manual',
    } as RequestInit);

    res.status(upstream.status);
    upstream.headers.forEach((value, key) => {
      if (!SUPPRESSED_RESPONSE_HEADERS.has(key.toLowerCase())) {
        res.setHeader(key, value);
      }
    });
    const setCookies = upstream.headers.getSetCookie?.() ?? [];
    if (setCookies.length > 0) {
      res.setHeader('set-cookie', setCookies);
    }

    res.send(Buffer.from(await upstream.arrayBuffer()));
  } catch (error) {
    res.status(502).json({ error: 'Bad gateway', detail: (error as Error).message });
  }
});

/**
 * Serve static files from /browser
 */
app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false,
  }),
);

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then((response) =>
      response ? writeResponseToNodeResponse(response, res) : next(),
    )
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);
