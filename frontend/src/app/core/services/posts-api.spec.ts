import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { PostDetail, PostSummary } from '../models/post.model';
import { PostsApi } from './posts-api';

describe('PostsApi', () => {
  let service: PostsApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PostsApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches posts list', () => {
    const mockPosts: PostSummary[] = [
      { slug: 'p1', title: 'Post 1', excerpt: 'e', tag: 'T', date: '2026-01-01', readMinutes: 5 },
    ];

    service.getPosts().subscribe((posts) => expect(posts).toEqual(mockPosts));

    const req = httpMock.expectOne('/api/posts');
    expect(req.request.method).toBe('GET');
    req.flush(mockPosts);
  });

  it('fetches a single post by slug', () => {
    const mockPost: PostDetail = {
      slug: 'p1',
      title: 'Post 1',
      content: '<p>hi</p>',
      tag: 'T',
      date: '2026-01-01',
      readMinutes: 5,
      likeCount: 3,
      comments: [],
    };

    service.getPost('p1').subscribe((post) => expect(post).toEqual(mockPost));

    const req = httpMock.expectOne('/api/posts/p1');
    expect(req.request.method).toBe('GET');
    req.flush(mockPost);
  });

  it('posts a new comment', () => {
    service.addComment('p1', { author: '@me', body: 'nice' }).subscribe((comment) => {
      expect(comment.author).toBe('@me');
    });

    const req = httpMock.expectOne('/api/posts/p1/comments');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ author: '@me', body: 'nice' });
    req.flush({ id: 1, author: '@me', body: 'nice', createdAt: '2026-01-01', likeCount: 0, isAuthor: false, parentCommentId: null });
  });

  it('toggles like state', () => {
    service.toggleLike('p1', true).subscribe((result) => {
      expect(result.likeCount).toBe(25);
    });

    const req = httpMock.expectOne('/api/posts/p1/like');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ liked: true });
    req.flush({ likeCount: 25 });
  });
});
