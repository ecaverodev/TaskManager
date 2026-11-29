import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MessageService } from 'primeng/api';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SoundService } from '../sound/sound.service';
import { serverMessageInterceptor } from './server-message.interceptor';

describe('serverMessageInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let toasts: jasmine.SpyObj<MessageService>;
  let sound: jasmine.SpyObj<SoundService>;
  const tasksUrl = `${environment.apiUrl}/tasks`;

  beforeEach(() => {
    toasts = jasmine.createSpyObj<MessageService>('MessageService', ['add']);
    sound  = jasmine.createSpyObj<SoundService>('SoundService', ['play']);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([serverMessageInterceptor])),
        provideHttpClientTesting(),
        { provide: MessageService, useValue: toasts },
        { provide: SoundService, useValue: sound },
      ],
    });
    http    = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('shows the server\'s message exactly as sent (decoded), with no text of its own', async () => {
    const response = firstValueFrom(http.post(tasksUrl, {}));
    backend.expectOne(tasksUrl).flush({}, { headers: { 'X-Message': encodeURIComponent('Cuenta creada. ¡Bienvenido!') } });
    await response;

    expect(toasts.add).toHaveBeenCalledOnceWith(jasmine.objectContaining({
      severity: 'success',
      summary:  'Cuenta creada. ¡Bienvenido!',
    }));
  });

  it('shows nothing when the server sends no message', async () => {
    const response = firstValueFrom(http.get(tasksUrl));
    backend.expectOne(tasksUrl).flush([]);
    await response;

    expect(toasts.add).not.toHaveBeenCalled();
    expect(sound.play).not.toHaveBeenCalled();
  });

  it('plays the success chime together with the server\'s toast', async () => {
    const response = firstValueFrom(http.post(tasksUrl, {}));
    backend.expectOne(tasksUrl).flush({}, { headers: { 'X-Message': 'Task%20created.' } });
    await response;

    expect(sound.play).toHaveBeenCalledOnceWith('success');
  });

  it('plays the "paper into the bin" sound when a delete is confirmed', async () => {
    const response = firstValueFrom(http.delete(`${tasksUrl}/1`));
    backend.expectOne(`${tasksUrl}/1`).flush(null, { status: 204, statusText: 'No Content', headers: { 'X-Message': 'Task%20deleted.' } });
    await response;

    expect(sound.play).toHaveBeenCalledOnceWith('delete');
  });

  it('plays the error sound when a change fails, but not when a read fails', async () => {
    const failedSave = firstValueFrom(http.post(tasksUrl, {})).catch(() => undefined);
    backend.expectOne(tasksUrl).flush({}, { status: 400, statusText: 'Bad Request' });
    await failedSave;
    expect(sound.play).toHaveBeenCalledOnceWith('error');

    sound.play.calls.reset();
    const failedRead = firstValueFrom(http.get(tasksUrl)).catch(() => undefined);
    backend.expectOne(tasksUrl).flush({}, { status: 500, statusText: 'Server Error' });
    await failedRead;
    expect(sound.play).not.toHaveBeenCalled();
  });
});
