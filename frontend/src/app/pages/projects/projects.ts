import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

import { I18n } from '../../core/services/i18n';
import { ProjectsApi } from '../../core/services/projects-api';

type Filter = 'ALL' | 'RUST' | 'C#' | 'GO';

@Component({
  selector: 'app-projects',
  imports: [],
  templateUrl: './projects.html',
  styleUrl: './projects.css',
})
export class Projects {
  protected readonly i18n = inject(I18n);

  private readonly projectsApi = inject(ProjectsApi);

  readonly projects = toSignal(this.projectsApi.getProjects(), { initialValue: [] });
  readonly filters: Filter[] = ['ALL', 'RUST', 'C#', 'GO'];
  readonly activeFilter = signal<Filter>('ALL');

  readonly filteredProjects = computed(() => {
    const filter = this.activeFilter();
    if (filter === 'ALL') {
      return this.projects();
    }
    return this.projects().filter((p) => p.category.toUpperCase().includes(filter));
  });

  setFilter(filter: Filter): void {
    this.activeFilter.set(filter);
  }
}
