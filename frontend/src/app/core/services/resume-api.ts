import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from '../config/api-base-url.token';
import { Resume } from '../models/resume.model';

@Injectable({
  providedIn: 'root',
})
export class ResumeApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getResume(): Observable<Resume> {
    return this.http.get<Resume>(`${this.baseUrl}/resume`);
  }
}
