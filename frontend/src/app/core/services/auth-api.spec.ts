import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AuthSession } from '../models/auth.model';
import { AuthApi } from './auth-api';

describe('AuthApi', () => {
  let service: AuthApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches the current session', () => {
    const mockSession: AuthSession = { authenticated: false, login: null, avatarUrl: null };

    service.getSession().subscribe((session) => expect(session).toEqual(mockSession));

    const req = httpMock.expectOne('/api/auth/me');
    expect(req.request.method).toBe('GET');
    req.flush(mockSession);
  });

  it('posts to logout', () => {
    service.logout().subscribe();

    const req = httpMock.expectOne('/api/auth/logout');
    expect(req.request.method).toBe('POST');
    req.flush(null);
  });

  it('builds a login URL with an encoded return path', () => {
    expect(service.loginUrl('/admin')).toBe('/api/auth/github/login?returnUrl=%2Fadmin');
  });

  it('defaults the return path to /admin', () => {
    expect(service.loginUrl()).toBe('/api/auth/github/login?returnUrl=%2Fadmin');
  });
});
