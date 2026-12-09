import { TestBed } from '@angular/core/testing';
import enTranslations from './en.json';
import { I18nService } from './i18n.service';
import ukTranslations from './uk.json';

describe('I18nService', () => {
  let service: I18nService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    service = TestBed.inject(I18nService);
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('defaults to English when localStorage has no saved language', () => {
    expect(service.lang()).toBe('en');
    expect(service.t('nav.catalog')).toBe('Catalog');
  });

  it('toggles between English and Ukrainian and persists to localStorage', () => {
    service.toggleLanguage();
    expect(service.lang()).toBe('uk');
    expect(localStorage.getItem('auction_platform_lang')).toBe('uk');

    service.toggleLanguage();
    expect(service.lang()).toBe('en');
    expect(localStorage.getItem('auction_platform_lang')).toBe('en');
  });

  it('interpolates template parameters and falls back to key when missing', () => {
    const text = service.t('toast.auctionEnded', { status: 'Sold' });
    expect(text).toContain('Sold');
    expect(service.t('nonexistent.translation.key')).toBe('nonexistent.translation.key');
  });

  it('keeps AuctionHouse untranslated in both English and Ukrainian', () => {
    service.setLanguage('en');
    expect(service.t('nav.brand')).toBe('AuctionHouse');

    service.setLanguage('uk');
    expect(service.t('nav.brand')).toBe('AuctionHouse');
    expect(JSON.stringify(ukTranslations)).not.toContain('АукціонДім');
  });

  it('has matching translation keys across en.json and uk.json', () => {
    const enKeys = Object.keys(enTranslations).sort();
    const ukKeys = Object.keys(ukTranslations).sort();
    expect(ukKeys).toEqual(enKeys);
  });
});
