import { Injectable, signal } from '@angular/core';

export interface ConfirmRequest {
  header:          string;
  message:         string;
  acceptLabel:     string;
  rejectLabel:     string;
  acceptSeverity?: 'danger' | 'primary';
}

@Injectable({ providedIn: 'root' })
export class ConfirmService {
  readonly pendingRequest = signal<ConfirmRequest | null>(null);
  private resolvePendingAnswer: ((accepted: boolean) => void) | null = null;

  ask(request: ConfirmRequest): Promise<boolean> {
    this.cancelPendingQuestion();
    this.pendingRequest.set(request);
    return new Promise<boolean>((resolve) => (this.resolvePendingAnswer = resolve));
  }

  accept(): void {
    this.answer(true);
  }

  reject(): void {
    this.answer(false);
  }

  private cancelPendingQuestion(): void {
    this.resolvePendingAnswer?.(false);
  }

  private answer(accepted: boolean): void {
    this.pendingRequest.set(null);
    const resolve             = this.resolvePendingAnswer;
    this.resolvePendingAnswer = null;
    resolve?.(accepted);
  }
}
