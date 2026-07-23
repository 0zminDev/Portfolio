import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

import { I18n } from '../../core/services/i18n';
import { ProjectsApi } from '../../core/services/projects-api';

const NO_LANGUAGE_CATEGORY = 'REPOSITORY';
const ALL = 'ALL';

function primaryLanguage(category: string): string {
  return category.split(' · ')[0];
}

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
  readonly activeFilter = signal<string>(ALL);

  /** Filter buttons derived from whatever languages are actually present, rather than a hardcoded list. */
  readonly filters = computed<string[]>(() => {
    const languages = new Set<string>();
    for (const project of this.projects()) {
      const language = primaryLanguage(project.category);
      if (language && language !== NO_LANGUAGE_CATEGORY) {
        languages.add(language);
      }
    }
    return [ALL, ...Array.from(languages).sort()];
  });

  readonly filteredProjects = computed(() => {
    const filter = this.activeFilter();
    if (filter === ALL) {
      return this.projects();
    }
    return this.projects().filter((p) => primaryLanguage(p.category) === filter);
  });

  setFilter(filter: string): void {
    this.activeFilter.set(filter);
  }
}
