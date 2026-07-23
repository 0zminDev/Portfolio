import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/home/home').then((m) => m.Home),
    title: '0zmin.dev — Jakub Oźmina',
  },
  {
    path: 'resume',
    loadComponent: () => import('./pages/resume/resume').then((m) => m.Resume),
    title: 'Resume — 0zmin.dev',
  },
  {
    path: 'projects',
    loadComponent: () => import('./pages/projects/projects').then((m) => m.Projects),
    title: 'Projects — 0zmin.dev',
  },
  {
    path: 'blog',
    loadComponent: () => import('./pages/blog/blog').then((m) => m.Blog),
    title: 'Blog — 0zmin.dev',
  },
  {
    path: 'blog/:slug',
    loadComponent: () => import('./pages/blog-post/blog-post').then((m) => m.BlogPost),
    title: 'Blog — 0zmin.dev',
  },
  {
    path: 'admin',
    loadComponent: () => import('./pages/admin/admin').then((m) => m.Admin),
    title: 'Admin — 0zmin.dev',
  },
  { path: '**', redirectTo: '' },
];
