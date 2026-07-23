import { beforeEach } from 'vitest';

// Prevent language/preference state written to localStorage by one spec
// (e.g. via I18n.toggle()) from leaking into unrelated specs sharing the
// same jsdom window across the Vitest run.
beforeEach(() => {
  localStorage.clear();
});
