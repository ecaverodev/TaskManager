import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { isOwnApiUrl } from '../api-url';
import { LanguageService } from './language.service';

export const acceptLanguageInterceptor: HttpInterceptorFn = (request, next) => {
  if (!isOwnApiUrl(request.url)) return next(request);
  const language = inject(LanguageService).currentLanguage();
  return next(request.clone({ setHeaders: { 'Accept-Language': language } }));
};
