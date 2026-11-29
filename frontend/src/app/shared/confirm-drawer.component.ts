import { Component, effect, inject, untracked, viewChild } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { Drawer, DrawerModule } from 'primeng/drawer';
import { ConfirmService } from '../core/confirm/confirm.service';
import { SoundService } from '../core/sound/sound.service';
import { releaseDrawerBackdrop } from './release-drawer-backdrop';

@Component({
  selector: 'app-confirm-drawer',
  imports:  [ButtonModule, DrawerModule],
  template: `
    @let request = confirm.pendingRequest();
    <p-drawer
      #drawer
      [visible]="request !== null"
      (visibleChange)="!$event && dismiss()"
      position="right"
      [header]="request?.header ?? ''"
      styleClass="confirm-drawer"
    >
      @if (request) {
        <div class="confirm">
          <div class="confirm__icon" [class.confirm__icon--danger]="request.acceptSeverity === 'danger'">
            <i class="pi pi-exclamation-triangle"></i>
          </div>
          <p class="confirm__message">{{ request.message }}</p>
          <footer class="confirm__actions">
            <button
              pButton
              type="button"
              severity="secondary"
              [outlined]="true"
              data-no-click-sound
              [label]="request.rejectLabel"
              (click)="dismiss()"
            ></button>
            <button
              pButton
              type="button"
              [severity]="request.acceptSeverity === 'danger' ? 'danger' : 'primary'"
              [label]="request.acceptLabel"
              (click)="confirm.accept()"
              class="confirm__accept"
            ></button>
          </footer>
        </div>
      }
    </p-drawer>
  `,
  styles: `
    .confirm {
      display: grid;
      gap: 1.1rem;
      padding-top: 0.5rem;
    }

    .confirm__icon {
      display: grid;
      place-items: center;
      width: 3rem;
      height: 3rem;
      border-radius: 14px;
      background: color-mix(in srgb, var(--p-primary-color) 14%, transparent);
      color: var(--p-primary-color);
      font-size: 1.3rem;
    }

    .confirm__icon--danger {
      background: color-mix(in srgb, var(--p-red-500) 14%, transparent);
      color: var(--p-red-500);
    }

    .confirm__message {
      margin: 0;
      font-size: 1rem;
      line-height: 1.55;
      color: var(--p-text-color);
      overflow-wrap: anywhere;
    }

    .confirm__actions {
      display: flex;
      justify-content: flex-end;
      gap: 0.6rem;
      margin-top: 0.5rem;
    }
  `,
})
export class ConfirmDrawerComponent {
  readonly confirm        = inject(ConfirmService);
  private readonly sound  = inject(SoundService);
  private readonly drawer = viewChild<Drawer>('drawer');

  constructor() {
    effect(() => this.releaseBackdropOnceAnswered());
  }

  dismiss(): void {
    if (this.confirm.pendingRequest() === null) return;
    this.sound.play('dismiss');
    this.confirm.reject();
  }

  private releaseBackdropOnceAnswered(): void {
    const isAnswered = this.confirm.pendingRequest() === null;
    if (isAnswered) releaseDrawerBackdrop(untracked(() => this.drawer()));
  }
}
