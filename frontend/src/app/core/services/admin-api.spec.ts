import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AdminPost } from '../models/admin-post.model';
import { AdminApi } from './admin-api';

describe('AdminApi', () => {
  let service: AdminApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AdminApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches admin posts', () => {
    const mockPosts: AdminPost[] = [
      { slug: 'p1', title: 'Post 1', date: '2026-01-01', tags: ['a'], excerpt: null, body: 'body' },
    ];

    service.getPosts().subscribe((posts) => expect(posts).toEqual(mockPosts));

    const req = httpMock.expectOne('/api/admin/posts');
    expect(req.request.method).toBe('GET');
    req.flush(mockPosts);
  });

  it('publishes a post via PUT', () => {
    const request = { title: 'New', date: '2026-01-01', tags: ['a'], excerpt: null, body: 'body' };

    service.publish('new-post', request).subscribe((post) => expect(post.slug).toBe('new-post'));

    const req = httpMock.expectOne('/api/admin/posts/new-post');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(request);
    req.flush({ slug: 'new-post', ...request });
  });
});
