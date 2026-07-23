import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from '../config/api-base-url.token';
import { Comment, CreateCommentRequest, PostDetail, PostSummary } from '../models/post.model';

@Injectable({
  providedIn: 'root',
})
export class PostsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getPosts(): Observable<PostSummary[]> {
    return this.http.get<PostSummary[]>(`${this.baseUrl}/posts`);
  }

  getPost(slug: string): Observable<PostDetail> {
    return this.http.get<PostDetail>(`${this.baseUrl}/posts/${slug}`);
  }

  addComment(slug: string, request: CreateCommentRequest): Observable<Comment> {
    return this.http.post<Comment>(`${this.baseUrl}/posts/${slug}/comments`, request);
  }

  toggleLike(slug: string, liked: boolean): Observable<{ likeCount: number }> {
    return this.http.post<{ likeCount: number }>(`${this.baseUrl}/posts/${slug}/like`, { liked });
  }
}
