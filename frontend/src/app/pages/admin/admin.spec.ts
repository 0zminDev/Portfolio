import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PostSummary } from '../../core/models/post.model';
import { Admin } from './admin';

describe('Admin', () => {
  let component: Admin;
  let fixture: ComponentFixture<Admin>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Admin],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Admin);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/posts').flush([]);
    expect(component).toBeTruthy();
  });

  it('lists published posts fetched from the API', () => {
    fixture.detectChanges();
    const posts: PostSummary[] = [
      { slug: 'p1', title: 'Post 1', excerpt: 'e', tag: 'T', date: '2026-01-01', readMinutes: 5 },
      { slug: 'p2', title: 'Post 2', excerpt: 'e', tag: 'T', date: '2026-01-02', readMinutes: 5 },
    ];
    httpMock.expectOne('/api/posts').flush(posts);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Post 1');
    expect(text).toContain('Post 2');
    expect(text).toContain('PUBLISHED (2)');
  });
});
