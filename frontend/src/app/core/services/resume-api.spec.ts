import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { Resume } from '../models/resume.model';
import { ResumeApi } from './resume-api';

describe('ResumeApi', () => {
  let service: ResumeApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ResumeApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches resume data', () => {
    const mockResume: Resume = { experience: [], education: [], skills: [] };

    service.getResume().subscribe((resume) => expect(resume).toEqual(mockResume));

    const req = httpMock.expectOne('/api/resume');
    expect(req.request.method).toBe('GET');
    req.flush(mockResume);
  });
});
