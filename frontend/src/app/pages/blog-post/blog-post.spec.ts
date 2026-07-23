import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { PostDetail } from '../../core/models/post.model';
import { BlogPost } from './blog-post';

describe('BlogPost', () => {
  let component: BlogPost;
  let fixture: ComponentFixture<BlogPost>;
  let httpMock: HttpTestingController;

  const mockPost: PostDetail = {
    slug: 'rust-game-engine',
    title: 'Why Rust',
    content: '<p>hello</p>',
    tag: 'GAMEDEV',
    date: '2026-06-14',
    readMinutes: 9,
    likeCount: 24,
    comments: [
      { id: 1, author: '@a', body: 'top', createdAt: '2026-06-15', likeCount: 1, isAuthor: false, parentCommentId: null },
      { id: 2, author: '@0zminDev', body: 'reply', createdAt: '2026-06-15', likeCount: 2, isAuthor: true, parentCommentId: 1 },
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BlogPost],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(BlogPost);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.componentRef.setInput('slug', 'rust-game-engine');
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('loads the post for the given slug and renders it', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts/rust-game-engine').flush(mockPost);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Why Rust');
    expect(text).toContain('hello');
  });

  it('groups replies under their parent comment', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts/rust-game-engine').flush(mockPost);
    fixture.detectChanges();

    expect(component.topLevelComments().map((c) => c.id)).toEqual([1]);
    expect(component.repliesTo(1).map((c) => c.id)).toEqual([2]);
  });

  it('shows a not-found state when the API 404s', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts/rust-game-engine').flush('not found', { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();

    expect(component.notFound()).toBe(true);
  });

  it('toggles like and updates the like count', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts/rust-game-engine').flush(mockPost);
    fixture.detectChanges();

    component.toggleLike();
    const likeReq = httpMock.expectOne('/api/posts/rust-game-engine/like');
    expect(likeReq.request.body).toEqual({ liked: true });
    likeReq.flush({ likeCount: 25 });

    expect(component.liked()).toBe(true);
    expect(component.post()?.likeCount).toBe(25);
  });

  it('submits a new comment and appends it to the list', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts/rust-game-engine').flush(mockPost);
    fixture.detectChanges();

    component.commentAuthor.set('@tester');
    component.commentBody.set('nice post');
    component.submitComment();

    const req = httpMock.expectOne('/api/posts/rust-game-engine/comments');
    expect(req.request.body).toEqual({ author: '@tester', body: 'nice post' });
    req.flush({ id: 3, author: '@tester', body: 'nice post', createdAt: '2026-06-20', likeCount: 0, isAuthor: false, parentCommentId: null });

    expect(component.post()?.comments.length).toBe(3);
    expect(component.commentAuthor()).toBe('');
  });

  it('does not submit a comment with an empty body', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts/rust-game-engine').flush(mockPost);
    fixture.detectChanges();

    component.commentAuthor.set('@tester');
    component.commentBody.set('   ');
    component.submitComment();

    httpMock.expectNone('/api/posts/rust-game-engine/comments');
  });
});
