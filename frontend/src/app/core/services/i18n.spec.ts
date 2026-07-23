import { TestBed } from '@angular/core/testing';

import { I18n } from './i18n';

describe('I18n', () => {
  let service: I18n;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(I18n);
  });

  it('defaults to English', () => {
    expect(service.lang()).toBe('en');
    expect(service.t().nav.home).toBe('HOME');
  });

  it('toggle switches between en and pl', () => {
    service.toggle();
    expect(service.lang()).toBe('pl');
    expect(service.t().nav.home).toBe('START');

    service.toggle();
    expect(service.lang()).toBe('en');
  });

  it('langBtn reflects the language not currently active', () => {
    expect(service.langBtn()).toBe('EN / PL');
    service.toggle();
    expect(service.langBtn()).toBe('PL / EN');
  });
});
