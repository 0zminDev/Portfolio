import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';

import { I18n } from '../../core/services/i18n';
import { PostsApi } from '../../core/services/posts-api';

@Component({
  selector: 'app-blog',
  imports: [RouterLink],
  templateUrl: './blog.html',
  styleUrl: './blog.css',
})
export class Blog {
  protected readonly i18n = inject(I18n);

  private readonly postsApi = inject(PostsApi);

  readonly posts = toSignal(this.postsApi.getPosts(), { initialValue: [] });
}
