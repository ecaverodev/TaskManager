import { Component, HostListener, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ToastModule } from 'primeng/toast';
import { SoundService } from './core/sound/sound.service';
import { ConfirmDrawerComponent } from './shared/confirm-drawer.component';

const CLICKABLE_ELEMENTS_SELECTOR      = 'button, [role="button"], [role="tab"], a.p-button';
const SILENT_CLICK_AREA_SELECTOR       = '[data-no-click-sound]';
const NON_PRINTABLE_TEXT_EDITING_KEYS  = new Set(['Backspace', 'Delete', 'Enter']);
const INPUT_TYPES_WITH_KEYSTROKE_SOUND = ['text', 'email', 'search', 'url', 'tel', 'number'];

@Component({
  selector: 'app-root',
  imports:  [RouterOutlet, ToastModule, ConfirmDrawerComponent],
  template: `
    <router-outlet />
    <p-toast position="top-right" />
    @defer (on idle) {
      <app-confirm-drawer />
    }
  `,
})
export class App {
  private readonly sound = inject(SoundService);

  @HostListener('document:click', ['$event'])
  playClickSound(event: MouseEvent): void {
    const clickedElement = (event.target as Element | null)?.closest(CLICKABLE_ELEMENTS_SELECTOR);
    if (clickedElement && !isDisabled(clickedElement) && !clickedElement.closest(SILENT_CLICK_AREA_SELECTOR)) {
      this.sound.play('click');
    }
  }

  @HostListener('document:keydown', ['$event'])
  playKeystrokeSound(event: KeyboardEvent): void {
    if (isShortcutOrAutoRepeat(event)) return;
    if (editsText(event) && acceptsKeystrokeSound(event.target)) this.sound.play('keystroke');
  }
}

function isDisabled(element: Element): boolean {
  return element.hasAttribute('disabled') || element.getAttribute('aria-disabled') === 'true';
}

function isShortcutOrAutoRepeat(event: KeyboardEvent): boolean {
  return event.ctrlKey || event.altKey || event.metaKey || event.repeat;
}

function editsText(event: KeyboardEvent): boolean {
  const isPrintableCharacter = event.key.length === 1;
  return isPrintableCharacter || NON_PRINTABLE_TEXT_EDITING_KEYS.has(event.key);
}

function acceptsKeystrokeSound(target: EventTarget | null): boolean {
  if (target instanceof HTMLTextAreaElement) return !target.readOnly;
  if (!(target instanceof HTMLInputElement) || target.readOnly) return false;
  return INPUT_TYPES_WITH_KEYSTROKE_SOUND.includes(target.type);
}
