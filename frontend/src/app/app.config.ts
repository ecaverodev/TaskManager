import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  provideZoneChangeDetection,
} from '@angular/core';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideTranslateLoader, provideTranslateService } from '@ngx-translate/core';
import { MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { ColorModeService, DARK_MODE_CLASS } from './core/color-mode.service';
import { acceptLanguageInterceptor } from './core/i18n/accept-language.interceptor';
import { BundledTranslateLoader, LanguageService } from './core/i18n/language.service';
import { IrisThemePreset } from './core/iris-theme-preset';
import { serverMessageInterceptor } from './core/notifications/server-message.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([authInterceptor, acceptLanguageInterceptor, serverMessageInterceptor])),
    MessageService,
    provideAnimationsAsync(),
    provideTranslateService({
      loader:       provideTranslateLoader(BundledTranslateLoader),
      fallbackLang: 'en',
    }),
    provideAppInitializer(function applySavedLanguageAndColorModeBeforeFirstRender() {
      inject(LanguageService);
      inject(ColorModeService);
    }),
    providePrimeNG({
      theme: {
        preset: IrisThemePreset,
        options: {
          darkModeSelector: `.${DARK_MODE_CLASS}`,
        },
      },
    }),
  ],
};
