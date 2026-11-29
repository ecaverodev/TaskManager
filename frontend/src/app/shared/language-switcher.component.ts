import { Component, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { LanguageService, SUPPORTED_LANGUAGES } from '../core/i18n/language.service';

@Component({
  selector: 'app-language-switcher',
  imports:  [TranslatePipe],
  template: `
    <div class="language-switcher" role="group" [attr.aria-label]="'common.language' | translate">
      @for (language of supportedLanguages; track language.code) {
        <button
          type="button"
          class="language-switcher__option"
          [class.language-switcher__option--active]="languageService.currentLanguage() === language.code"
          [attr.aria-pressed]="languageService.currentLanguage() === language.code"
          [attr.title]="language.nativeName"
          (click)="languageService.switchTo(language.code)"
        >
          {{ language.shortLabel }}
        </button>
      }
    </div>
  `,
  styles: `
    .language-switcher {
      display: inline-flex;
      padding: 3px;
      gap: 2px;
      border: 1px solid var(--p-content-border-color);
      border-radius: 999px;
      background: var(--app-subtle-surface);
    }

    .language-switcher__option {
      min-width: 2.6rem;
      height: 1.85rem;
      padding: 0 0.7rem;
      border: none;
      border-radius: 999px;
      background: transparent;
      color: var(--p-text-muted-color);
      font: inherit;
      font-size: 0.78rem;
      font-weight: 600;
      letter-spacing: 0.03em;
      cursor: pointer;
      transition: background 0.15s ease, color 0.15s ease, box-shadow 0.15s ease;

      &:hover:not(.language-switcher__option--active) {
        color: var(--p-text-color);
      }

      &:focus-visible {
        outline: 2px solid var(--p-primary-color);
        outline-offset: 1px;
      }
    }

    .language-switcher__option--active {
      background: var(--p-primary-color);
      color: var(--p-primary-contrast-color);
      box-shadow: 0 1px 3px rgb(37 28 77 / 0.15);
    }
  `,
})
export class LanguageSwitcherComponent {
  readonly languageService    = inject(LanguageService);
  readonly supportedLanguages = SUPPORTED_LANGUAGES;
}
