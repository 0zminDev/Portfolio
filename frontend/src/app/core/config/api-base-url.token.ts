import { InjectionToken } from '@angular/core';

/**
 * Resolved differently per platform: the browser always talks to same-origin
 * `/api` (proxied by the Express SSR server / reverse proxy in prod, and by
 * the Angular CLI dev-server proxy locally), while the server renderer calls
 * the backend directly to avoid an unnecessary network hop back through itself.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '/api',
});
