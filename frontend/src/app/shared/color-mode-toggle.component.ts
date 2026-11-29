import { Component, computed, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ColorModeService } from '../core/color-mode.service';

@Component({
  selector: 'app-color-mode-toggle',
  imports:  [TranslatePipe],
  template: `
    <button
      type="button"
      class="color-mode-btn"
      [attr.aria-label]="switchToOtherModeLabelKey() | translate"
      [attr.title]="switchToOtherModeLabelKey() | translate"
      (click)="colorMode.toggle()"
    >
      <i [class]="otherModeIconClass()"></i>
    </button>
  `,
  styles: `
    .color-mode-btn {
      display: grid;
      place-items: center;
      width: 2.45rem;
      height: 2.45rem;
      border: 1px solid var(--p-content-border-color);
      border-radius: 999px;
      background: var(--app-subtle-surface);
      color: var(--p-text-muted-color);
      cursor: pointer;
      transition: color 0.15s ease, background 0.15s ease, transform 0.3s ease;

      &:hover {
        color: var(--p-primary-color);
        transform: rotate(-20deg);
      }

      &:focus-visible {
        outline: 2px solid var(--p-primary-color);
        outline-offset: 2px;
      }
    }
  `,
})
export class ColorModeToggleComponent {
  readonly colorMode = inject(ColorModeService);

  private readonly isDarkMode        = computed(() => this.colorMode.mode() === 'dark');
  readonly switchToOtherModeLabelKey = computed(() => (this.isDarkMode() ? 'common.lightMode' : 'common.darkMode'));
  readonly otherModeIconClass        = computed(() => (this.isDarkMode() ? 'pi pi-sun' : 'pi pi-moon'));
}
