import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

import { I18n } from '../../core/services/i18n';
import { ResumeApi } from '../../core/services/resume-api';
import { Resume as ResumeModel } from '../../core/models/resume.model';

const EMPTY_RESUME: ResumeModel = { experience: [], education: [], skills: [] };

@Component({
  selector: 'app-resume',
  imports: [],
  templateUrl: './resume.html',
  styleUrl: './resume.css',
})
export class Resume {
  protected readonly i18n = inject(I18n);

  private readonly resumeApi = inject(ResumeApi);

  readonly resume = toSignal(this.resumeApi.getResume(), { initialValue: EMPTY_RESUME });
}
