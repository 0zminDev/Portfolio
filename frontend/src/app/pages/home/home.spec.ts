import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Project } from '../../core/models/project.model';
import { PostSummary } from '../../core/models/post.model';
import { Home } from './home';

describe('Home', () => {
  let component: Home;
  let fixture: ComponentFixture<Home>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Home],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Home);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush([]);
    httpMock.expectOne('/api/posts').flush([]);
    expect(component).toBeTruthy();
  });

  it('shows only the first 3 projects and first 2 posts', () => {
    fixture.detectChanges();

    const projects: Project[] = Array.from({ length: 6 }, (_, i) => ({
      slug: `p${i}`,
      name: `PROJECT_${i}`,
      category: 'CAT',
      description: 'desc',
      repoPath: 'a/b',
    }));
    const posts: PostSummary[] = Array.from({ length: 4 }, (_, i) => ({
      slug: `post-${i}`,
      title: `Post ${i}`,
      excerpt: 'e',
      tag: 'T',
      date: '2026-01-01',
      readMinutes: 5,
    }));

    httpMock.expectOne('/api/projects').flush(projects);
    httpMock.expectOne('/api/posts').flush(posts);
    fixture.detectChanges();

    expect(component.featuredProjects().length).toBe(3);
    expect(component.recentPosts().length).toBe(2);
  });

  it('formats an ISO date as MM / YYYY', () => {
    httpMock.expectOne('/api/projects').flush([]);
    httpMock.expectOne('/api/posts').flush([]);
    expect(component.formatDate('2026-06-14')).toBe('06 / 2026');
  });
});
