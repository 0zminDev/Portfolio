import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AdminPost } from '../../core/models/admin-post.model';
import { AuthSession } from '../../core/models/auth.model';
import { Admin } from './admin';

describe('Admin', () => {
  let component: Admin;
  let fixture: ComponentFixture<Admin>;
  let httpMock: HttpTestingController;

  const mockPosts: AdminPost[] = [
    { slug: 'first-post', title: 'First Post', date: '2026-06-14', tags: ['gamedev'], excerpt: null, body: 'Body one.' },
    { slug: 'second-post', title: 'Second Post', date: '2026-01-01', tags: ['misc'], excerpt: 'ex', body: 'Body two.' },
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Admin],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(Admin);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  function flushUnauthenticated(): void {
    httpMock.expectOne('/api/auth/me').flush({ authenticated: false, login: null, avatarUrl: null } satisfies AuthSession);
  }

  function flushAuthenticated(): void {
    httpMock
      .expectOne('/api/auth/me')
      .flush({ authenticated: true, login: '0zminDev', avatarUrl: null } satisfies AuthSession);
    httpMock.expectOne('/api/admin/posts').flush(mockPosts);
  }

  it('should create', () => {
    fixture.detectChanges();
    flushUnauthenticated();
    expect(component).toBeTruthy();
  });

  it('shows a sign-in link when not authenticated', () => {
    fixture.detectChanges();
    flushUnauthenticated();
    fixture.detectChanges();

    const link = (fixture.nativeElement as HTMLElement).querySelector<HTMLAnchorElement>('a.btn-primary');
    expect(link).toBeTruthy();
    expect(link!.getAttribute('href')).toBe('/api/auth/github/login?returnUrl=%2Fadmin');
  });

  it('loads and shows the post list when authenticated', () => {
    fixture.detectChanges();
    flushAuthenticated();
    fixture.detectChanges();

    expect(component.posts().length).toBe(2);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('First Post');
    expect(text).toContain('Second Post');
  });

  it('selects the first post automatically after loading', () => {
    fixture.detectChanges();
    flushAuthenticated();

    expect(component.selectedSlug()).toBe('first-post');
    expect(component.title()).toBe('First Post');
    expect(component.tagsInput()).toBe('gamedev');
  });

  it('selectPost populates the editor fields', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.selectPost(mockPosts[1]);

    expect(component.selectedSlug()).toBe('second-post');
    expect(component.title()).toBe('Second Post');
    expect(component.excerpt()).toBe('ex');
    expect(component.body()).toBe('Body two.');
  });

  it('newPost clears the editor and deselects the current post', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.newPost();

    expect(component.selectedSlug()).toBeNull();
    expect(component.title()).toBe('');
    expect(component.body()).toBe('');
  });

  it('publish() on a new post derives the slug from the title', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.newPost();
    component.title.set('A Brand New Post!');
    component.body.set('Some content.');
    component.publish();

    const req = httpMock.expectOne('/api/admin/posts/a-brand-new-post');
    expect(req.request.method).toBe('PUT');
    req.flush({ slug: 'a-brand-new-post', title: 'A Brand New Post!', date: component.date(), tags: [], excerpt: null, body: 'Some content.' });

    httpMock.expectOne('/api/admin/posts').flush([]); // reload after publish
    expect(component.published()).toBe(true);
  });

  it('publish() on an existing post reuses its slug', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.body.set('Updated body.');
    component.publish();

    const req = httpMock.expectOne('/api/admin/posts/first-post');
    req.flush({ slug: 'first-post', title: component.title(), date: component.date(), tags: [], excerpt: null, body: 'Updated body.' });
    httpMock.expectOne('/api/admin/posts').flush([]);
  });

  it('publish() surfaces the backend error message on failure', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.publish();
    const req = httpMock.expectOne('/api/admin/posts/first-post');
    req.flush({ detail: 'Repo does not exist yet.' }, { status: 502, statusText: 'Bad Gateway' });

    expect(component.publishError()).toBe('Repo does not exist yet.');
    expect(component.publishing()).toBe(false);
  });

  it('does not publish with an empty title or body', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.title.set('');
    component.publish();

    httpMock.expectNone((r) => r.method === 'PUT');
  });

  it('logout() clears the session and post list', () => {
    fixture.detectChanges();
    flushAuthenticated();

    component.logout();
    httpMock.expectOne('/api/auth/logout').flush(null);

    expect(component.session().authenticated).toBe(false);
    expect(component.posts()).toEqual([]);
  });
});
