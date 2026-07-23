import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

import { I18n } from '../../core/services/i18n';
import { PostsApi } from '../../core/services/posts-api';

/**
 * Editorial mockup matching the design's "repo-backed CMS" concept — the
 * published-post list is real (fetched from the API), but the markdown
 * editor/GitHub-sync panel is presentational, matching the source design's
 * own prototype scope rather than a functioning GitHub integration.
 */
@Component({
  selector: 'app-admin',
  imports: [],
  templateUrl: './admin.html',
  styleUrl: './admin.css',
})
export class Admin {
  protected readonly i18n = inject(I18n);

  private readonly postsApi = inject(PostsApi);

  readonly posts = toSignal(this.postsApi.getPosts(), { initialValue: [] });
}
