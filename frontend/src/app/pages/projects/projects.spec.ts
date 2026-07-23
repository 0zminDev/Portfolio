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
    { slug: 'liftoff', name: 'LIFTOFF', category: 'ASSEMBLY', description: 'bootloader', repoPath: 'a/liftoff' },
    { slug: 'aroundu', name: 'AROUNDU', category: 'C#', description: 'social app', repoPath: 'a/Aroundu' },
    { slug: 'aicc', name: 'AICC', category: 'RUST', description: '', repoPath: 'a/aicc' },
    { slug: 'xdgforce', name: 'XDGFORCE', category: 'RUST', description: '', repoPath: 'a/xdgforce' },
    { slug: 'cvt', name: 'CVT', category: 'REPOSITORY', description: 'cli tool', repoPath: 'a/cvt' },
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
    expect(component.filteredProjects().length).toBe(5);
  });

  it('derives filter buttons from the languages actually present, excluding the no-language fallback', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush(mockProjects);

    expect(component.filters()).toEqual(['ALL', 'ASSEMBLY', 'C#', 'RUST']);
  });

  it('filters projects by primary language', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush(mockProjects);

    component.setFilter('RUST');
    expect(component.filteredProjects().map((p) => p.slug).sort()).toEqual(['aicc', 'xdgforce']);

    component.setFilter('C#');
    expect(component.filteredProjects().map((p) => p.slug)).toEqual(['aroundu']);

    component.setFilter('ALL');
    expect(component.filteredProjects().length).toBe(5);
  });

  it('repositories with no detected language are only reachable via ALL', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/projects').flush(mockProjects);

    expect(component.filters()).not.toContain('REPOSITORY');
    expect(component.filteredProjects().map((p) => p.slug)).toContain('cvt');
  });
});
