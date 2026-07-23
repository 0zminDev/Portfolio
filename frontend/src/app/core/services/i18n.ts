import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

export type Lang = 'en' | 'pl';

export interface Dictionary {
  heroKicker: string;
  hero1: string;
  hero2: string;
  hero3: string;
  hero4: string;
  downloadCv: string;
  currently: string;
  location: string;
  projects: string;
  allProjects: string;
  allPosts: string;
  contact: string;
  contactSub: string;
  experience: string;
  education: string;
  skills: string;
  languages: string;
  afterHours: string;
  projectsTitle: string;
  blogKicker: string;
  blogTitle: string;
  backToBlog: string;
  morePosts: string;
  adminTitle: string;
  saveDraft: string;
  publish: string;
  published: string;
  drafts: string;
  newPost: string;
  preview: string;
  words: string;
  metadata: string;
  date: string;
  source: string;
  connected: string;
  lastSync: string;
  publishNote: string;
  deployed: string;
  changeRepo: string;
  comments: string;
  reply: string;
  writeComment: string;
  signIn: string;
  postComment: string;
  nav: { home: string; resume: string; projects: string; blog: string };
}

const EN: Dictionary = {
  heroKicker: 'JAKUB OŹMINA — FULLSTACK .NET DEVELOPER',
  hero1: 'Robust',
  hero2: 'systems.',
  hero3: 'Game engines',
  hero4: 'after hours.',
  downloadCv: 'DOWNLOAD CV',
  currently: 'CURRENTLY',
  location: 'LOCATION',
  projects: 'PROJECTS',
  allProjects: 'ALL PROJECTS',
  allPosts: 'ALL POSTS',
  contact: 'CONTACT',
  contactSub:
    'Open to interesting engineering conversations — .NET, architecture, Rust, game engines, quant. The fastest way to reach me is email.',
  experience: 'EXPERIENCE',
  education: 'EDUCATION',
  skills: 'SKILLS',
  languages: 'LANGUAGES',
  afterHours: 'AFTER HOURS',
  projectsTitle: 'Things I build',
  blogKicker: 'ENGINEERING NOTES',
  blogTitle: 'Writing',
  backToBlog: 'BACK TO BLOG',
  morePosts: 'MORE POSTS',
  adminTitle: 'Blog editor',
  saveDraft: 'SAVE DRAFT',
  publish: 'PUBLISH',
  published: 'PUBLISHED',
  drafts: 'DRAFTS',
  newPost: 'NEW POST',
  preview: 'PREVIEW',
  words: 'words',
  metadata: 'METADATA',
  date: 'DATE',
  source: 'SOURCE',
  connected: 'CONNECTED',
  lastSync: 'last sync',
  publishNote:
    'Publishing commits the markdown file to your GitHub repo. The site rebuilds automatically — the repo is the CMS.',
  deployed: 'deployed',
  changeRepo: 'CHANGE REPOSITORY',
  comments: 'COMMENTS',
  reply: 'REPLY',
  writeComment: 'Write a comment…',
  signIn: 'sign in with github',
  postComment: 'POST COMMENT',
  nav: { home: 'HOME', resume: 'RESUME', projects: 'PROJECTS', blog: 'BLOG' },
};

const PL: Dictionary = {
  heroKicker: 'JAKUB OŹMINA — FULLSTACK .NET DEVELOPER',
  hero1: 'Solidne',
  hero2: 'systemy.',
  hero3: 'Silniki gier',
  hero4: 'po godzinach.',
  downloadCv: 'POBIERZ CV',
  currently: 'OBECNIE',
  location: 'LOKALIZACJA',
  projects: 'PROJEKTY',
  allProjects: 'WSZYSTKIE PROJEKTY',
  allPosts: 'WSZYSTKIE WPISY',
  contact: 'KONTAKT',
  contactSub:
    'Otwarty na ciekawe rozmowy inżynierskie — .NET, architektura, Rust, silniki gier, quant. Najszybciej złapiesz mnie mailem.',
  experience: 'DOŚWIADCZENIE',
  education: 'EDUKACJA',
  skills: 'UMIEJĘTNOŚCI',
  languages: 'JĘZYKI',
  afterHours: 'PO GODZINACH',
  projectsTitle: 'Co buduję',
  blogKicker: 'NOTATKI INŻYNIERSKIE',
  blogTitle: 'Teksty',
  backToBlog: 'WRÓĆ DO BLOGA',
  morePosts: 'WIĘCEJ WPISÓW',
  adminTitle: 'Edytor bloga',
  saveDraft: 'ZAPISZ SZKIC',
  publish: 'OPUBLIKUJ',
  published: 'OPUBLIKOWANE',
  drafts: 'SZKICE',
  newPost: 'NOWY WPIS',
  preview: 'PODGLĄD',
  words: 'słów',
  metadata: 'METADANE',
  date: 'DATA',
  source: 'ŹRÓDŁO',
  connected: 'POŁĄCZONO',
  lastSync: 'synchronizacja',
  publishNote:
    'Publikacja commituje plik markdown do repozytorium na GitHubie. Strona buduje się automatycznie — repo jest CMS-em.',
  deployed: 'wdrożono',
  changeRepo: 'ZMIEŃ REPOZYTORIUM',
  comments: 'KOMENTARZE',
  reply: 'ODPOWIEDZ',
  writeComment: 'Napisz komentarz…',
  signIn: 'zaloguj przez github',
  postComment: 'DODAJ KOMENTARZ',
  nav: { home: 'START', resume: 'CV', projects: 'PROJEKTY', blog: 'BLOG' },
};

const DICTIONARIES: Record<Lang, Dictionary> = { en: EN, pl: PL };
const STORAGE_KEY = '0zmindev.lang';

@Injectable({
  providedIn: 'root',
})
export class I18n {
  private readonly platformId = inject(PLATFORM_ID);
  private readonly isBrowser = isPlatformBrowser(this.platformId);

  readonly lang = signal<Lang>(this.readInitialLang());
  readonly t = computed<Dictionary>(() => DICTIONARIES[this.lang()]);
  readonly langBtn = computed(() => (this.lang() === 'en' ? 'EN / PL' : 'PL / EN'));

  toggle(): void {
    const next: Lang = this.lang() === 'en' ? 'pl' : 'en';
    this.lang.set(next);
    if (this.isBrowser) {
      localStorage.setItem(STORAGE_KEY, next);
    }
  }

  private readInitialLang(): Lang {
    if (!this.isBrowser) {
      return 'en';
    }
    const stored = localStorage.getItem(STORAGE_KEY);
    return stored === 'pl' || stored === 'en' ? stored : 'en';
  }
}
