import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Resume as ResumeModel } from '../../core/models/resume.model';
import { Resume } from './resume';

describe('Resume', () => {
  let component: Resume;
  let fixture: ComponentFixture<Resume>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Resume],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(Resume);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/resume').flush({ experience: [], education: [], skills: [] });
    expect(component).toBeTruthy();
  });

  it('renders experience, education, and skills from the API', () => {
    fixture.detectChanges();

    const mockResume: ResumeModel = {
      experience: [{ title: 'Engineer', organization: 'ACME', period: '2025 — NOW', bullets: ['Did things'] }],
      education: [{ degree: 'BSc', institution: 'Uni', status: 'COMPLETED' }],
      skills: [{ name: 'LANGUAGES', skills: ['C#', 'Rust'] }],
    };
    httpMock.expectOne('/api/resume').flush(mockResume);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Engineer');
    expect(text).toContain('BSc');
    expect(text).toContain('LANGUAGES');
    expect(text).toContain('Rust');
  });
});
