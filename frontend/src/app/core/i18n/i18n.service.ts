import { Injectable, signal } from '@angular/core';
import enTranslations from './en.json';
import ukTranslations from './uk.json';

export type AppLanguage = 'en' | 'uk';

const STORAGE_KEY = 'auction_platform_lang';

const DICTIONARIES: Record<AppLanguage, Record<string, string>> = {
  en: enTranslations,
  uk: ukTranslations
};

@Injectable({ providedIn: 'root' })
export class I18nService {
  readonly lang = signal<AppLanguage>(this.loadInitialLanguage());

  toggleLanguage(): void {
    const next: AppLanguage = this.lang() === 'en' ? 'uk' : 'en';
    this.setLanguage(next);
  }

  setLanguage(lang: AppLanguage): void {
    this.lang.set(lang);
    localStorage.setItem(STORAGE_KEY, lang);
  }

  t(key: string, params?: Record<string, string | number>): string {
    const dict = DICTIONARIES[this.lang()];
    let value = dict[key] ?? DICTIONARIES.en[key] ?? key;
    if (params) {
      for (const [paramKey, paramValue] of Object.entries(params)) {
        value = value.replaceAll(`{{${paramKey}}}`, String(paramValue));
      }
    }
    return value;
  }

  private loadInitialLanguage(): AppLanguage {
    const saved = localStorage.getItem(STORAGE_KEY);
    return saved === 'uk' ? 'uk' : 'en';
  }
}
