import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';

import { AdminPost } from '../../core/models/admin-post.model';
import { AuthSession } from '../../core/models/auth.model';
import { AdminApi } from '../../core/services/admin-api';
import { AuthApi } from '../../core/services/auth-api';
import { I18n } from '../../core/services/i18n';

const EMPTY_SESSION: AuthSession = { authenticated: false, login: null, avatarUrl: null };

/**
 * Real GitHub-backed blog editor, gated behind GitHub OAuth (only the
 * configured site-owner login satisfies the backend's SiteOwner policy).
 *
 * Note: the session check runs client-side only — during SSR there's no
 * browser cookie to forward to the backend, so a first server-rendered
 * paint always shows the signed-out state and swaps to the real one after
 * hydration re-checks the session. Acceptable for a low-traffic, owner-only
 * admin page; not attempting SSR cookie forwarding for this.
 */
@Component({
  selector: 'app-admin',
  imports: [],
  templateUrl: './admin.html',
  styleUrl: './admin.css',
})
export class Admin {
  protected readonly i18n = inject(I18n);

  private readonly authApi = inject(AuthApi);
  private readonly adminApi = inject(AdminApi);

  readonly session = signal<AuthSession>(EMPTY_SESSION);
  readonly sessionLoaded = signal(false);
  readonly posts = signal<AdminPost[]>([]);

  readonly selectedSlug = signal<string | null>(null);
  readonly title = signal('');
  readonly date = signal(today());
  readonly tagsInput = signal('');
  readonly excerpt = signal('');
  readonly body = signal('');

  readonly publishing = signal(false);
  readonly publishError = signal<string | null>(null);
  readonly published = signal(false);

  readonly loginUrl = this.authApi.loginUrl('/admin');

  constructor() {
    this.authApi.getSession().subscribe((session) => {
      this.session.set(session);
      this.sessionLoaded.set(true);
      if (session.authenticated) {
        this.loadPosts();
      }
    });
  }

  private loadPosts(): void {
    this.adminApi.getPosts().subscribe((posts) => {
      this.posts.set(posts);
      if (posts.length > 0 && !this.selectedSlug()) {
        this.selectPost(posts[0]);
      }
    });
  }

  selectPost(post: AdminPost): void {
    this.selectedSlug.set(post.slug);
    this.title.set(post.title);
    this.date.set(post.date);
    this.tagsInput.set(post.tags.join(', '));
    this.excerpt.set(post.excerpt ?? '');
    this.body.set(post.body);
    this.published.set(false);
    this.publishError.set(null);
  }

  newPost(): void {
    this.selectedSlug.set(null);
    this.title.set('');
    this.date.set(today());
    this.tagsInput.set('');
    this.excerpt.set('');
    this.body.set('');
    this.published.set(false);
    this.publishError.set(null);
  }

  publish(): void {
    const title = this.title().trim();
    const body = this.body().trim();
    if (!title || !body || this.publishing()) {
      return;
    }

    const slug = this.selectedSlug() ?? slugify(title);
    const tags = this.tagsInput()
      .split(',')
      .map((t) => t.trim())
      .filter((t) => t.length > 0);

    this.publishing.set(true);
    this.publishError.set(null);
    this.adminApi.publish(slug, { title, date: this.date(), tags, excerpt: this.excerpt() || null, body }).subscribe({
      next: (post) => {
        this.publishing.set(false);
        this.published.set(true);
        this.selectedSlug.set(post.slug);
        this.loadPosts();
      },
      error: (err: HttpErrorResponse) => {
        this.publishing.set(false);
        this.publishError.set(typeof err.error === 'string' ? err.error : (err.error?.detail ?? 'Failed to publish.'));
      },
    });
  }

  logout(): void {
    this.authApi.logout().subscribe(() => {
      this.session.set(EMPTY_SESSION);
      this.posts.set([]);
      this.newPost();
    });
  }

  wordCount(): number {
    return this.body().trim().length === 0 ? 0 : this.body().trim().split(/\s+/).length;
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function slugify(title: string): string {
  return title
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/(^-|-$)/g, '');
}
