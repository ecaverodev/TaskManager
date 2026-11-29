import { TestBed } from '@angular/core/testing';
import { AUDIO_CONTEXT_FACTORY, SoundService } from './sound.service';

const NOISE_BURST                 = -1;
const EFFECTS_SWITCH_STORAGE_KEY  = 'taskmanager.sound';
const KEYBOARD_SWITCH_STORAGE_KEY = 'taskmanager.sound.typing';

function createRecordingFakeAudioContext() {
  const playedFrequencies: number[] = [];
  const fakeAudioParam              = () => ({ value: 0, setValueAtTime() {}, linearRampToValueAtTime() {}, exponentialRampToValueAtTime() {} });
  const audioContext = {
    state:       'running',
    currentTime: 0,
    sampleRate:  8000,
    destination: {},
    createBuffer: (_channelCount: number, length: number) => ({ getChannelData: () => new Float32Array(length) }),
    createBufferSource: () => ({
      buffer: null,
      connect: (destination: unknown) => destination,
      start: () => playedFrequencies.push(NOISE_BURST),
      stop() {},
    }),
    createBiquadFilter: () => ({ type: 'bandpass', Q: { value: 0 }, frequency: fakeAudioParam(), connect: (destination: unknown) => destination }),
    resume: jasmine.createSpy('resume').and.resolveTo(),
    createGain: () => ({ gain: fakeAudioParam(), connect: (destination: unknown) => destination }),
    createOscillator: () => {
      const oscillator = {
        type: 'sine',
        frequency: {
          value: 0,
          setValueAtTime(frequencyHz: number) { this.value = frequencyHz; },
          exponentialRampToValueAtTime() {},
        },
        connect: (destination: unknown) => destination,
        start: () => playedFrequencies.push(oscillator.frequency.value),
        stop() {},
      };
      return oscillator;
    },
  };
  return { audioContext, playedFrequencies };
}

describe('SoundService', () => {
  let fakeAudio: ReturnType<typeof createRecordingFakeAudioContext>;
  let service: SoundService;

  function clearStoredSwitches(): void {
    localStorage.removeItem(EFFECTS_SWITCH_STORAGE_KEY);
    localStorage.removeItem(KEYBOARD_SWITCH_STORAGE_KEY);
  }

  beforeEach(() => {
    clearStoredSwitches();
    fakeAudio = createRecordingFakeAudioContext();
    TestBed.configureTestingModule({
      providers: [{ provide: AUDIO_CONTEXT_FACTORY, useValue: () => fakeAudio.audioContext as unknown as AudioContext }],
    });
    service = TestBed.inject(SoundService);
  });

  afterEach(clearStoredSwitches);

  const fundamentalsAmong = (candidateFrequencies: number[]) =>
    fakeAudio.playedFrequencies.filter((frequency) => candidateFrequencies.includes(frequency));

  it('is on by default and plays "saved" as a rising marimba arpeggio G5–B5–D6', () => {
    service.play('success');
    expect(fundamentalsAmong([784, 988, 1175])).toEqual([784, 988, 1175]);
    const noteAndMalletOvertoneThreeTimes = 6;
    expect(fakeAudio.playedFrequencies.length).toBe(noteAndMalletOvertoneThreeTimes);
  });

  it('plays errors as two falling low marimba notes', () => {
    service.play('error');
    expect(fundamentalsAmong([330, 311])).toEqual([330, 311]);
  });

  it('cancel / Esc plays two soft notes stepping down (the opposite of "saved")', () => {
    service.play('dismiss');
    expect(fundamentalsAmong([1175, 784])).toEqual([1175, 784]);
  });

  it('click is a wooden tap: a short knock plus a tiny noise click', () => {
    service.play('click');
    expect(fakeAudio.playedFrequencies).toEqual([1050, NOISE_BURST]);
  });

  it('delete sounds like paper into the bin: crumpling crackles, then a low thud', () => {
    service.play('delete');
    const crumpleCracklesPlusLanding = 19;
    const thudPosition               = 18;
    expect(fakeAudio.playedFrequencies.filter((frequency) => frequency === NOISE_BURST).length).toBe(crumpleCracklesPlusLanding);
    expect(fakeAudio.playedFrequencies).toContain(95);
    expect(fakeAudio.playedFrequencies.indexOf(95)).toBe(thudPosition);
  });

  it('keyboard sounds: one soft pop per key, with their own on/off switch', () => {
    service.play('keystroke');
    expect(fakeAudio.playedFrequencies.length).toBe(1);
    expect(fakeAudio.playedFrequencies[0]).toBeGreaterThanOrEqual(1400);
    expect(fakeAudio.playedFrequencies[0]).toBeLessThanOrEqual(1700);

    service.setKeyboardSoundsEnabled(false);
    fakeAudio.playedFrequencies.length = 0;
    service.play('keystroke');
    expect(fakeAudio.playedFrequencies).toEqual([]);
    expect(localStorage.getItem(KEYBOARD_SWITCH_STORAGE_KEY)).toBe('off');
  });

  it('muting sound effects also silences the keyboard', () => {
    service.setEffectsEnabled(false);
    service.play('keystroke');
    expect(fakeAudio.playedFrequencies).toEqual([]);
  });

  it('plays nothing when muted, and remembers the choice', () => {
    service.toggleEffects();
    service.play('click');

    expect(fakeAudio.playedFrequencies).toEqual([]);
    expect(localStorage.getItem(EFFECTS_SWITCH_STORAGE_KEY)).toBe('off');
  });

  it('turning sound back on gives a click as feedback', () => {
    service.toggleEffects();
    service.toggleEffects();
    expect(service.effectsEnabled()).toBeTrue();
    expect(fakeAudio.playedFrequencies).toEqual([1050, NOISE_BURST]);
  });

  it('wakes up a suspended audio context (browsers start it suspended)', () => {
    fakeAudio.audioContext.state = 'suspended';
    service.play('click');
    expect(fakeAudio.audioContext.resume).toHaveBeenCalled();
  });

  it('never throws when the browser has no audio', () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [{ provide: AUDIO_CONTEXT_FACTORY, useValue: () => null }] });
    expect(() => TestBed.inject(SoundService).play('success')).not.toThrow();
  });
});
