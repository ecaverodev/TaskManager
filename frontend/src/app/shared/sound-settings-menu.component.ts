import { Component, computed, ElementRef, inject, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { Popover, PopoverModule } from 'primeng/popover';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SoundService } from '../core/sound/sound.service';
import { alignPopoverToRightEdge } from './align-popover-to-right-edge';

@Component({
  selector: 'app-sound-settings-menu',
  imports:  [FormsModule, TranslatePipe, PopoverModule, ToggleSwitchModule],
  template: `
    <button
      #speakerButton
      type="button"
      class="sound-btn"
      data-no-click-sound
      aria-haspopup="dialog"
      [attr.aria-label]="'common.sound' | translate"
      [attr.title]="'common.sound' | translate"
      (click)="settingsPanel.toggle($event)"
    >
      <i [class]="speakerIconClass()"></i>
    </button>

    <p-popover #settingsPanel appendTo="body" styleClass="sound-panel" (onShow)="alignPanelToSpeakerRightEdge()">
      <div class="sound-panel__body" data-no-click-sound>
        <strong class="sound-panel__title">{{ 'common.sound' | translate }}</strong>

        <label class="sound-row">
          <span>
            <span class="sound-row__label">{{ 'common.soundEffects' | translate }}</span>
            <small>{{ 'common.soundEffectsHint' | translate }}</small>
          </span>
          <p-toggleswitch
            inputId="sound-effects"
            [ngModel]="sound.effectsEnabled()"
            (ngModelChange)="sound.setEffectsEnabled($event)"
          />
        </label>

        <label class="sound-row" [class.sound-row--off]="!sound.effectsEnabled()">
          <span>
            <span class="sound-row__label">{{ 'common.soundKeyboard' | translate }}</span>
            <small>{{ 'common.soundKeyboardHint' | translate }}</small>
          </span>
          <p-toggleswitch
            inputId="sound-keyboard"
            [disabled]="!sound.effectsEnabled()"
            [ngModel]="sound.keyboardSoundsEnabled()"
            (ngModelChange)="sound.setKeyboardSoundsEnabled($event)"
          />
        </label>
      </div>
    </p-popover>
  `,
  styles: `
    .sound-btn {
      display: grid;
      place-items: center;
      width: 2.45rem;
      height: 2.45rem;
      border: 1px solid var(--p-content-border-color);
      border-radius: 999px;
      background: var(--app-subtle-surface);
      color: var(--p-text-muted-color);
      cursor: pointer;
      transition: color 0.15s ease, background 0.15s ease;

      &:hover {
        color: var(--p-primary-color);
      }

      &:focus-visible {
        outline: 2px solid var(--p-primary-color);
        outline-offset: 2px;
      }
    }

    .sound-panel__body {
      display: grid;
      gap: 0.85rem;
      width: min(290px, 80vw);
    }

    .sound-panel__title {
      font-size: 0.95rem;
    }

    .sound-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      cursor: pointer;

      small {
        display: block;
        margin-top: 0.15rem;
        color: var(--p-text-muted-color);
        font-size: 0.78rem;
      }
    }

    .sound-row__label {
      font-weight: 500;
    }

    .sound-row--off {
      opacity: 0.55;
      cursor: default;
    }
  `,
})
export class SoundSettingsMenuComponent {
  readonly sound = inject(SoundService);

  private readonly settingsPanel = viewChild.required<Popover>('settingsPanel');
  private readonly speakerButton = viewChild.required<ElementRef<HTMLButtonElement>>('speakerButton');

  readonly speakerIconClass = computed(() => (this.sound.effectsEnabled() ? 'pi pi-volume-up' : 'pi pi-volume-off'));

  alignPanelToSpeakerRightEdge(): void {
    alignPopoverToRightEdge(this.settingsPanel(), this.speakerButton().nativeElement);
  }
}
