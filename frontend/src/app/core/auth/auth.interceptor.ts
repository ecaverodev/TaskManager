import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { isOwnApiUrl } from '../api-url';
import { AuthService } from './auth.service';

const CREDENTIAL_ENDPOINT_URLS = [`${environment.apiUrl}/auth/login`, `${environment.apiUrl}/auth/register`];

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth                  = inject(AuthService);
  const isCredentialRequest   = CREDENTIAL_ENDPOINT_URLS.some((url) => request.url.startsWith(url));
  const isProtectedApiRequest = isOwnApiUrl(request.url) && !isCredentialRequest;
  const token                 = auth.token();

  const outgoingRequest =
    isProtectedApiRequest && token
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request;

  return next(outgoingRequest).pipe(
    catchError((error: unknown) => {
      const tokenRejected = error instanceof HttpErrorResponse && error.status === HttpStatusCode.Unauthorized;
      if (tokenRejected && isProtectedApiRequest) auth.logout();
      return throwError(() => error);
    }),
  );
};
