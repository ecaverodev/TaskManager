import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { MessageService } from 'primeng/api';
import { tap } from 'rxjs';
import { isOwnApiUrl } from '../api-url';
import { SoundEffect, SoundService } from '../sound/sound.service';

export const SERVER_MESSAGE_HEADER = 'X-Message';
const TOAST_LIFETIME_MS            = 3000;

export const serverMessageInterceptor: HttpInterceptorFn = (request, next) => {
  const toasts = inject(MessageService);
  const sound  = inject(SoundService);
  if (!isOwnApiUrl(request.url)) return next(request);

  const isChangeRequest                = request.method !== 'GET';
  const confirmationSound: SoundEffect = request.method === 'DELETE' ? 'delete' : 'success';

  return next(request).pipe(
    tap({
      next: (event) => {
        if (!(event instanceof HttpResponse)) return;
        const encodedMessage = event.headers.get(SERVER_MESSAGE_HEADER);
        if (!encodedMessage) return;
        toasts.add({ severity: 'success', summary: decodeURIComponent(encodedMessage), life: TOAST_LIFETIME_MS });
        sound.play(confirmationSound);
      },
      error: () => {
        if (isChangeRequest) sound.play('error');
      },
    }),
  );
};
