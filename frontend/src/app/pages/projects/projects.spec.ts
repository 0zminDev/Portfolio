import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Project } from '../../core/models/project.model';
import { Projects } from './projects';

describe('Projects', () => {
  let component: Projects;
  let fixture: ComponentFixture<Projects>;
  let httpMock: HttpTestingController;

  const mockProjects: Project[] = [
    { slug: 'flux-engine', name: 'FLUX_ENGINE', category: 'RUST · VULKAN', description: 'd', repoPath: 'a/b' },
    { slug: 'aroundu', name: 'AROUNDU', category: 'C# · .NET', description: 'd', repoPath: 'a/c' },
    { slug: 'sjctl', name: 'SJCTL', category: 'GO · CLI', description: 'd', repoPath: 'a/d' },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Projects],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Projects);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush([]);
    expect(component).toBeTruthy();
  });

  it('defaults to showing all projects', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush(mockProjects);
    expect(component.filteredProjects().length).toBe(3);
  });

  it('filters projects by category keyword', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush(mockProjects);

    component.setFilter('RUST');
    expect(component.filteredProjects().map((p) => p.slug)).toEqual(['flux-engine']);

    component.setFilter('GO');
    expect(component.filteredProjects().map((p) => p.slug)).toEqual(['sjctl']);

    component.setFilter('ALL');
    expect(component.filteredProjects().length).toBe(3);
  });
});
