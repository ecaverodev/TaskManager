import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';
import { readFromLocalStorage, writeToLocalStorageIfAllowed } from './storage/local-storage';

export type ColorMode = 'light' | 'dark';

export const DARK_MODE_CLASS    = 'app-dark';
const COLOR_MODE_STORAGE_KEY    = 'taskmanager.colorMode';
const SYSTEM_PREFERS_DARK_QUERY = '(prefers-color-scheme: dark)';

@Injectable({ providedIn: 'root' })
export class ColorModeService {
  private readonly document = inject(DOCUMENT);

  readonly mode = signal<ColorMode>(this.savedOrSystemColorMode());

  constructor() {
    this.applyToDocument(this.mode());
  }

  toggle(): void {
    const nextMode: ColorMode = this.mode() === 'dark' ? 'light' : 'dark';
    this.mode.set(nextMode);
    writeToLocalStorageIfAllowed(COLOR_MODE_STORAGE_KEY, nextMode);
    this.applyToDocument(nextMode);
  }

  private applyToDocument(mode: ColorMode): void {
    const rootElement = this.document.documentElement;
    rootElement.classList.toggle(DARK_MODE_CLASS, mode === 'dark');
    rootElement.style.colorScheme = mode;
  }

  private savedOrSystemColorMode(): ColorMode {
    const savedMode = readFromLocalStorage(COLOR_MODE_STORAGE_KEY);
    if (savedMode === 'light' || savedMode === 'dark') return savedMode;
    return this.document.defaultView?.matchMedia?.(SYSTEM_PREFERS_DARK_QUERY).matches ? 'dark' : 'light';
  }
}
