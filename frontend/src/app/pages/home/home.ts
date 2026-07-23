import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';

import { I18n } from '../../core/services/i18n';
import { PostsApi } from '../../core/services/posts-api';
import { ProjectsApi } from '../../core/services/projects-api';
import { AsciiDonut } from '../../shared/ascii-donut/ascii-donut';

@Component({
  selector: 'app-home',
  imports: [RouterLink, AsciiDonut],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  protected readonly i18n = inject(I18n);

  private readonly projectsApi = inject(ProjectsApi);
  private readonly postsApi = inject(PostsApi);

  readonly featuredProjects = toSignal(
    this.projectsApi.getProjects().pipe(map((projects) => projects.slice(0, 3))),
    { initialValue: [] },
  );

  readonly recentPosts = toSignal(this.postsApi.getPosts().pipe(map((posts) => posts.slice(0, 2))), {
    initialValue: [],
  });

  formatDate(iso: string): string {
    const [year, month] = iso.split('-');
    return `${month} / ${year}`;
  }
}
