import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from '../config/api-base-url.token';
import { AdminPost, PublishPostRequest } from '../models/admin-post.model';

@Injectable({
  providedIn: 'root',
})
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getPosts(): Observable<AdminPost[]> {
    return this.http.get<AdminPost[]>(`${this.baseUrl}/admin/posts`);
  }

  publish(slug: string, request: PublishPostRequest): Observable<AdminPost> {
    return this.http.put<AdminPost>(`${this.baseUrl}/admin/posts/${slug}`, request);
  }
}
