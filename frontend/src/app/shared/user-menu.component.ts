import { Component, computed, ElementRef, inject, viewChild } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { AvatarModule } from 'primeng/avatar';
import { ButtonModule } from 'primeng/button';
import { Popover, PopoverModule } from 'primeng/popover';
import { AuthService } from '../core/auth/auth.service';
import { alignPopoverToRightEdge } from './align-popover-to-right-edge';

const MAX_INITIALS = 2;

@Component({
  selector: 'app-user-menu',
  imports:  [AvatarModule, ButtonModule, PopoverModule, TranslatePipe],
  template: `
    <button
      #avatarButton
      type="button"
      class="avatar-btn"
      [attr.aria-label]="'user.menu' | translate"
      aria-haspopup="dialog"
      (click)="accountPanel.toggle($event)"
    >
      <p-avatar [label]="initials()" shape="circle" styleClass="user-avatar" />
    </button>

    <p-popover #accountPanel appendTo="body" styleClass="user-popover" (onShow)="alignPanelToAvatarRightEdge()">
      <div class="user-card">
        <p-avatar [label]="initials()" shape="circle" size="xlarge" styleClass="user-avatar" />
        <div class="user-card__name">{{ auth.user()?.fullName }}</div>
        <div class="user-card__email">{{ auth.user()?.email }}</div>
        <button
          pButton
          type="button"
          icon="pi pi-sign-out"
          severity="secondary"
          [outlined]="true"
          [fluid]="true"
          [label]="'user.signOut' | translate"
          (click)="signOut()"
        ></button>
      </div>
    </p-popover>
  `,
  styles: `
    .avatar-btn {
      display: inline-grid;
      place-items: center;
      padding: 2px;
      border: none;
      border-radius: 999px;
      background: transparent;
      cursor: pointer;
      transition: box-shadow 0.15s ease;

      &:hover {
        box-shadow: 0 0 0 4px var(--app-subtle-surface);
      }

      &:focus-visible {
        outline: 2px solid var(--p-primary-color);
        outline-offset: 2px;
      }
    }

    .user-card {
      display: grid;
      justify-items: center;
      gap: 0.25rem;
      width: 16rem;
      padding: 0.75rem 0.5rem 0.25rem;
      text-align: center;
    }

    .user-card__name {
      margin-top: 0.6rem;
      font-weight: 600;
      font-size: 1.05rem;
      color: var(--p-text-color);
    }

    .user-card__email {
      margin-bottom: 1rem;
      font-size: 0.85rem;
      color: var(--p-text-muted-color);
      overflow-wrap: anywhere;
    }
  `,
})
export class UserMenuComponent {
  readonly auth = inject(AuthService);

  private readonly accountPanel = viewChild.required<Popover>('accountPanel');
  private readonly avatarButton = viewChild.required<ElementRef<HTMLButtonElement>>('avatarButton');

  readonly initials = computed(() =>
    (this.auth.user()?.fullName ?? '')
      .split(' ')
      .filter(Boolean)
      .slice(0, MAX_INITIALS)
      .map((namePart) => namePart[0]!.toUpperCase())
      .join(''),
  );

  alignPanelToAvatarRightEdge(): void {
    alignPopoverToRightEdge(this.accountPanel(), this.avatarButton().nativeElement);
  }

  signOut(): void {
    this.accountPanel().hide();
    this.auth.logout();
  }
}
