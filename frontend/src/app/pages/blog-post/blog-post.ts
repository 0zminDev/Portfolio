import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { I18n } from '../../core/services/i18n';
import { PostsApi } from '../../core/services/posts-api';
import { Comment, PostDetail } from '../../core/models/post.model';

@Component({
  selector: 'app-blog-post',
  imports: [RouterLink],
  templateUrl: './blog-post.html',
  styleUrl: './blog-post.css',
})
export class BlogPost {
  readonly slug = input.required<string>();

  protected readonly i18n = inject(I18n);
  private readonly postsApi = inject(PostsApi);

  readonly post = signal<PostDetail | null>(null);
  readonly notFound = signal(false);
  readonly liked = signal(false);
  readonly commentAuthor = signal('');
  readonly commentBody = signal('');
  readonly submitting = signal(false);

  readonly topLevelComments = computed<Comment[]>(
    () => this.post()?.comments.filter((c) => c.parentCommentId == null) ?? [],
  );

  constructor() {
    effect(() => {
      const slug = this.slug();
      this.notFound.set(false);
      this.post.set(null);
      this.liked.set(false);
      this.postsApi.getPost(slug).subscribe({
        next: (post) => this.post.set(post),
        error: () => this.notFound.set(true),
      });
    });
  }

  repliesTo(commentId: number): Comment[] {
    return this.post()?.comments.filter((c) => c.parentCommentId === commentId) ?? [];
  }

  toggleLike(): void {
    const current = this.post();
    if (!current) {
      return;
    }
    const nextLiked = !this.liked();
    this.postsApi.toggleLike(current.slug, nextLiked).subscribe((result) => {
      this.liked.set(nextLiked);
      this.post.set({ ...current, likeCount: result.likeCount });
    });
  }

  submitComment(): void {
    const current = this.post();
    const author = this.commentAuthor().trim();
    const body = this.commentBody().trim();
    if (!current || !author || !body || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.postsApi.addComment(current.slug, { author, body }).subscribe({
      next: (comment) => {
        this.post.set({ ...current, comments: [...current.comments, comment] });
        this.commentAuthor.set('');
        this.commentBody.set('');
        this.submitting.set(false);
      },
      error: () => this.submitting.set(false),
    });
  }
}
