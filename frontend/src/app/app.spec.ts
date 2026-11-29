import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { SoundService } from './core/sound/sound.service';

describe('App global sounds', () => {
  let app: App;
  let sound: jasmine.SpyObj<SoundService>;

  beforeEach(() => {
    sound = jasmine.createSpyObj<SoundService>('SoundService', ['play']);
    TestBed.configureTestingModule({ providers: [{ provide: SoundService, useValue: sound }] });
    app = TestBed.runInInjectionContext(() => new App());
  });

  function pressKey(target: Element, key: string, modifiers: KeyboardEventInit = {}): void {
    const event = new KeyboardEvent('keydown', { key, ...modifiers });
    Object.defineProperty(event, 'target', { value: target });
    app.playKeystrokeSound(event);
  }

  function inputOfType(type: string): HTMLInputElement {
    const input = document.createElement('input');
    input.type  = type;
    return input;
  }

  function clickOn(target: Element): void {
    const event = new MouseEvent('click');
    Object.defineProperty(event, 'target', { value: target });
    app.playClickSound(event);
  }

  function elementFromHtml(html: string): Element {
    const container     = document.createElement('div');
    container.innerHTML = html;
    return container.firstElementChild!;
  }

  it('clicks for buttons and tabs, also when the click lands on their label', () => {
    clickOn(elementFromHtml('<button>Save</button>'));
    clickOn(elementFromHtml('<div role="tab"><span>Open</span></div>').querySelector('span')!);
    expect(sound.play.calls.allArgs()).toEqual([['click'], ['click']]);
  });

  it('stays silent for disabled buttons and tabs', () => {
    clickOn(elementFromHtml('<button disabled>Save</button>'));
    clickOn(elementFromHtml('<div role="tab" aria-disabled="true">Open</div>'));
    expect(sound.play).not.toHaveBeenCalled();
  });

  it('ticks for letters, Backspace and Enter in text inputs and text areas', () => {
    pressKey(inputOfType('text'), 'a');
    pressKey(inputOfType('email'), 'Backspace');
    pressKey(document.createElement('textarea'), 'Enter');
    expect(sound.play.calls.allArgs()).toEqual([['keystroke'], ['keystroke'], ['keystroke']]);
  });

  it('stays silent in password fields', () => {
    pressKey(inputOfType('password'), 'a');
    expect(sound.play).not.toHaveBeenCalled();
  });

  it('stays silent for shortcuts, navigation keys and outside text fields', () => {
    pressKey(inputOfType('text'), 'c', { ctrlKey: true });
    pressKey(inputOfType('text'), 'ArrowLeft');
    pressKey(inputOfType('text'), 'Tab');
    pressKey(document.createElement('div'), 'a');
    expect(sound.play).not.toHaveBeenCalled();
  });
});
