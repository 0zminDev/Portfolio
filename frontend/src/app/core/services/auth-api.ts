import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from '../config/api-base-url.token';
import { AuthSession } from '../models/auth.model';

@Injectable({
  providedIn: 'root',
})
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getSession(): Observable<AuthSession> {
    return this.http.get<AuthSession>(`${this.baseUrl}/auth/me`);
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/auth/logout`, {});
  }

  /** A real `<a href>` target (full-page navigation), not an XHR call — OAuth redirects can't happen over fetch/XHR. */
  loginUrl(returnUrl = '/admin'): string {
    return `${this.baseUrl}/auth/github/login?returnUrl=${encodeURIComponent(returnUrl)}`;
  }
}
