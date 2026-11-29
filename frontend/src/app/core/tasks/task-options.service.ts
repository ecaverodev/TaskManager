import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { TaskListOptions } from './task.models';

@Injectable({ providedIn: 'root' })
export class TaskOptionsService {
  private readonly http = inject(HttpClient);
  private optionsRequest: Promise<TaskListOptions> | null = null;

  readonly loadedOptions = signal<TaskListOptions | null>(null);

  load(): Promise<TaskListOptions> {
    this.optionsRequest ??= firstValueFrom(this.http.get<TaskListOptions>(`${environment.apiUrl}/tasks/options`))
      .then((options) => {
        this.loadedOptions.set(options);
        return options;
      })
      .catch((error: unknown) => {
        this.optionsRequest = null;
        throw error;
      });
    return this.optionsRequest;
  }
}
