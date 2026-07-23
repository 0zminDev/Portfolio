import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  {
    // Content (projects, posts, likes, comments) is fetched live from the API
    // per request, so routes are server-rendered rather than prerendered.
    path: '**',
    renderMode: RenderMode.Server,
  },
];
