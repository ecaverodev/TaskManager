import { DOCUMENT, registerLocaleData } from '@angular/common';
import localeEs from '@angular/common/locales/es';
import { inject, Injectable, signal } from '@angular/core';
import { TranslateLoader, TranslateService, TranslationObject } from '@ngx-translate/core';
import { PrimeNG } from 'primeng/config';
import { Observable, of } from 'rxjs';
import { readFromLocalStorage, writeToLocalStorageIfAllowed } from '../storage/local-storage';
import { EN_TRANSLATIONS } from './en';
import { ES_TRANSLATIONS } from './es';

export type LanguageCode = 'en' | 'es';

export interface SupportedLanguage {
  code:       LanguageCode;
  nativeName: string;
  shortLabel: string;
}

export const SUPPORTED_LANGUAGES: readonly SupportedLanguage[] = [
  { code: 'en', nativeName: 'English', shortLabel: 'EN' },
  { code: 'es', nativeName: 'Español', shortLabel: 'ES' },
];

const LANGUAGE_STORAGE_KEY = 'taskmanager.lang';
const TRANSLATIONS_BY_LANGUAGE: Record<LanguageCode, TranslationObject> = { en: EN_TRANSLATIONS, es: ES_TRANSLATIONS };

registerLocaleData(localeEs, 'es');

export class BundledTranslateLoader implements TranslateLoader {
  getTranslation(language: string): Observable<TranslationObject> {
    return of(TRANSLATIONS_BY_LANGUAGE[language as LanguageCode] ?? EN_TRANSLATIONS);
  }
}

const PRIMENG_SPANISH_TEXTS = {
  dayNames:        ['domingo', 'lunes', 'martes', 'miércoles', 'jueves', 'viernes', 'sábado'],
  dayNamesShort:   ['dom', 'lun', 'mar', 'mié', 'jue', 'vie', 'sáb'],
  dayNamesMin:     ['D', 'L', 'M', 'X', 'J', 'V', 'S'],
  monthNames:      ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'septiembre', 'octubre', 'noviembre', 'diciembre'],
  monthNamesShort: ['ene', 'feb', 'mar', 'abr', 'may', 'jun', 'jul', 'ago', 'sep', 'oct', 'nov', 'dic'],
  today:           'Hoy',
  clear:           'Borrar',
  accept:          'Sí',
  reject:          'No',
  firstDayOfWeek:  1,
  weekHeader:      'Sem',
  emptyMessage:    'Sin resultados',
};

@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly translate           = inject(TranslateService);
  private readonly primeng             = inject(PrimeNG);
  private readonly document            = inject(DOCUMENT);
  private readonly primengEnglishTexts = { ...this.primeng.translation };

  readonly currentLanguage = signal<LanguageCode>(this.savedOrBrowserLanguage());

  constructor() {
    this.applyLanguage(this.currentLanguage());
  }

  switchTo(language: LanguageCode): void {
    if (language === this.currentLanguage()) return;
    this.currentLanguage.set(language);
    writeToLocalStorageIfAllowed(LANGUAGE_STORAGE_KEY, language);
    this.applyLanguage(language);
  }

  private applyLanguage(language: LanguageCode): void {
    this.translate.use(language);
    this.document.documentElement.lang = language;
    this.primeng.setTranslation(language === 'es' ? PRIMENG_SPANISH_TEXTS : this.primengEnglishTexts);
  }

  private savedOrBrowserLanguage(): LanguageCode {
    const savedLanguage = readFromLocalStorage(LANGUAGE_STORAGE_KEY);
    if (savedLanguage === 'en' || savedLanguage === 'es') return savedLanguage;
    return navigator.language.toLowerCase().startsWith('es') ? 'es' : 'en';
  }
}
