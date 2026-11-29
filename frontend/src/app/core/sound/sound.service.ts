import { Injectable, InjectionToken, inject, signal } from '@angular/core';
import { readFromLocalStorage, writeToLocalStorageIfAllowed } from '../storage/local-storage';

export type SoundEffect = 'click' | 'success' | 'error' | 'delete' | 'keystroke' | 'dismiss';

const EFFECTS_SWITCH_STORAGE_KEY  = 'taskmanager.sound';
const KEYBOARD_SWITCH_STORAGE_KEY = 'taskmanager.sound.typing';
const STORED_SWITCH_ON            = 'on';
const STORED_SWITCH_OFF           = 'off';

const NOTE_D_SHARP_4_HZ             = 311;
const NOTE_E4_HZ                    = 330;
const NOTE_G5_HZ                    = 784;
const NOTE_B5_HZ                    = 988;
const NOTE_D6_HZ                    = 1175;
const MALLET_OVERTONE_RATIO         = 3.93;
const PAPER_CRACKLE_COUNT           = 18;
const PAPER_LANDING_DELAY_SECONDS   = 0.36;
const SILENT_GAIN                   = 0.0001;
const STOP_DELAY_AFTER_FADE_SECONDS = 0.02;

type NavigatorWithUserActivation = Navigator & { userActivation?: { hasBeenActive: boolean } };
type WindowWithWebkitAudio       = Window & { webkitAudioContext?: typeof AudioContext };

export const AUDIO_CONTEXT_FACTORY = new InjectionToken<() => AudioContext | null>('AUDIO_CONTEXT_FACTORY', {
  providedIn: 'root',
  factory: () => createAudioContextOnceUserHasInteracted,
});

function createAudioContextOnceUserHasInteracted(): AudioContext | null {
  const userActivation = (navigator as NavigatorWithUserActivation).userActivation;
  if (userActivation && !userActivation.hasBeenActive) return null;
  const AudioContextConstructor = window.AudioContext ?? (window as WindowWithWebkitAudio).webkitAudioContext;
  return AudioContextConstructor ? new AudioContextConstructor() : null;
}

interface ToneOptions {
  frequencyHz:         number;
  glideToFrequencyHz?: number;
  waveform?:           OscillatorType;
  delaySeconds?:       number;
  durationSeconds:     number;
  volume:              number;
  attackSeconds?:      number;
}

interface NoiseBurstOptions {
  delaySeconds?:     number;
  durationSeconds:   number;
  volume:            number;
  filterType:        BiquadFilterType;
  filterFrequencyHz: number;
  filterQuality?:    number;
}

@Injectable({ providedIn: 'root' })
export class SoundService {
  private readonly createAudioContext       = inject(AUDIO_CONTEXT_FACTORY);
  private audioContext: AudioContext | null = null;

  readonly effectsEnabled        = signal(isStoredSwitchOn(EFFECTS_SWITCH_STORAGE_KEY));
  readonly keyboardSoundsEnabled = signal(isStoredSwitchOn(KEYBOARD_SWITCH_STORAGE_KEY));

  private readonly soundEffectPlayers: Record<SoundEffect, (audio: AudioContext) => void> = {
    click: (audio) => this.playPencilTapOnWood(audio),
    success: (audio) => this.playRisingMarimbaArpeggio(audio),
    error: (audio) => this.playTwoFallingLowMarimbaNotes(audio),
    dismiss: (audio) => this.playTwoSoftNotesSteppingDown(audio),
    delete: (audio) => this.playPaperThrownIntoTheBin(audio),
    keystroke: (audio) => this.playSoftKeyPop(audio),
  };

  toggleEffects(): void {
    this.setEffectsEnabled(!this.effectsEnabled());
  }

  setEffectsEnabled(enabled: boolean): void {
    this.effectsEnabled.set(enabled);
    storeSwitch(EFFECTS_SWITCH_STORAGE_KEY, enabled);
    if (enabled) this.play('click');
  }

  setKeyboardSoundsEnabled(enabled: boolean): void {
    this.keyboardSoundsEnabled.set(enabled);
    storeSwitch(KEYBOARD_SWITCH_STORAGE_KEY, enabled);
    if (enabled) this.play('keystroke');
  }

  play(effect: SoundEffect): void {
    if (!this.isAllowedToPlay(effect)) return;
    try {
      this.audioContext ??= this.createAudioContext();
      const audio = this.audioContext;
      if (!audio) return;
      if (audio.state === 'suspended') void audio.resume();
      this.soundEffectPlayers[effect](audio);
    } catch {}
  }

  private isAllowedToPlay(effect: SoundEffect): boolean {
    return this.effectsEnabled() && (effect !== 'keystroke' || this.keyboardSoundsEnabled());
  }

  private playPencilTapOnWood(audio: AudioContext): void {
    this.playTone(audio, { frequencyHz: 1050, glideToFrequencyHz: 800, durationSeconds: 0.035, volume: 0.09, attackSeconds: 0.001 });
    this.playNoiseBurst(audio, { durationSeconds: 0.012, volume: 0.04, filterType: 'bandpass', filterFrequencyHz: 2500, filterQuality: 3 });
  }

  private playRisingMarimbaArpeggio(audio: AudioContext): void {
    this.playMarimbaNote(audio, NOTE_G5_HZ, 0);
    this.playMarimbaNote(audio, NOTE_B5_HZ, 0.08);
    this.playMarimbaNote(audio, NOTE_D6_HZ, 0.16, 0.13, 0.6);
  }

  private playTwoFallingLowMarimbaNotes(audio: AudioContext): void {
    this.playMarimbaNote(audio, NOTE_E4_HZ, 0, 0.14);
    this.playMarimbaNote(audio, NOTE_D_SHARP_4_HZ, 0.12, 0.14, 0.5);
  }

  private playTwoSoftNotesSteppingDown(audio: AudioContext): void {
    this.playMarimbaNote(audio, NOTE_D6_HZ, 0, 0.08, 0.25);
    this.playMarimbaNote(audio, NOTE_G5_HZ, 0.07, 0.08, 0.35);
  }

  private playPaperThrownIntoTheBin(audio: AudioContext): void {
    for (let crackle = 0; crackle < PAPER_CRACKLE_COUNT; crackle++) {
      this.playNoiseBurst(audio, {
        delaySeconds:      Math.random() * 0.3,
        durationSeconds:   0.008 + Math.random() * 0.02,
        volume:            0.1 * (0.5 + Math.random() * 0.5),
        filterType:        'bandpass',
        filterFrequencyHz: 1500 + Math.random() * 3500,
        filterQuality:     2,
      });
    }
    this.playTone(audio, { frequencyHz: 95, glideToFrequencyHz: 55, delaySeconds: PAPER_LANDING_DELAY_SECONDS, durationSeconds: 0.16, volume: 0.18 });
    this.playNoiseBurst(audio, { delaySeconds: PAPER_LANDING_DELAY_SECONDS, durationSeconds: 0.06, volume: 0.05, filterType: 'lowpass', filterFrequencyHz: 600 });
  }

  private playSoftKeyPop(audio: AudioContext): void {
    const slightlyVariedFrequencyHz = 1400 + Math.random() * 300;
    this.playTone(audio, { frequencyHz: slightlyVariedFrequencyHz, glideToFrequencyHz: 700, durationSeconds: 0.018, volume: 0.05, attackSeconds: 0.001 });
  }

  private playMarimbaNote(audio: AudioContext, frequencyHz: number, delaySeconds: number, volume = 0.12, durationSeconds = 0.45): void {
    this.playTone(audio, { frequencyHz, delaySeconds, durationSeconds, volume, attackSeconds: 0.002 });
    this.playTone(audio, {
      frequencyHz: frequencyHz * MALLET_OVERTONE_RATIO,
      delaySeconds,
      durationSeconds: 0.06,
      volume:          volume * 0.35,
      attackSeconds:   0.001,
    });
  }

  private playTone(audio: AudioContext, tone: ToneOptions): void {
    const startTime  = audio.currentTime + (tone.delaySeconds ?? 0);
    const oscillator = audio.createOscillator();
    oscillator.type  = tone.waveform ?? 'sine';
    oscillator.frequency.setValueAtTime(tone.frequencyHz, startTime);
    if (tone.glideToFrequencyHz) {
      oscillator.frequency.exponentialRampToValueAtTime(tone.glideToFrequencyHz, startTime + tone.durationSeconds);
    }
    const fade = this.createFadeInFadeOutGain(audio, startTime, tone.volume, tone.attackSeconds ?? 0.004, tone.durationSeconds);
    oscillator.connect(fade).connect(audio.destination);
    oscillator.start(startTime);
    oscillator.stop(startTime + tone.durationSeconds + STOP_DELAY_AFTER_FADE_SECONDS);
  }

  private playNoiseBurst(audio: AudioContext, burst: NoiseBurstOptions): void {
    const startTime   = audio.currentTime + (burst.delaySeconds ?? 0);
    const sampleCount = Math.max(1, Math.floor(audio.sampleRate * burst.durationSeconds));
    const noiseBuffer = audio.createBuffer(1, sampleCount, audio.sampleRate);
    fillWithWhiteNoise(noiseBuffer.getChannelData(0));

    const source   = audio.createBufferSource();
    source.buffer  = noiseBuffer;
    const filter   = audio.createBiquadFilter();
    filter.type    = burst.filterType;
    filter.Q.value = burst.filterQuality ?? 1;
    filter.frequency.setValueAtTime(burst.filterFrequencyHz, startTime);
    const fade = this.createFadeInFadeOutGain(audio, startTime, burst.volume, 0.002, burst.durationSeconds);
    source.connect(filter).connect(fade).connect(audio.destination);
    source.start(startTime);
    source.stop(startTime + burst.durationSeconds + STOP_DELAY_AFTER_FADE_SECONDS);
  }

  private createFadeInFadeOutGain(
    audio: AudioContext,
    startTime: number,
    volume: number,
    attackSeconds: number,
    durationSeconds: number,
  ): GainNode {
    const fade = audio.createGain();
    fade.gain.setValueAtTime(SILENT_GAIN, startTime);
    fade.gain.linearRampToValueAtTime(volume, startTime + attackSeconds);
    fade.gain.exponentialRampToValueAtTime(SILENT_GAIN, startTime + durationSeconds);
    return fade;
  }
}

function fillWithWhiteNoise(samples: Float32Array): void {
  for (let sampleIndex = 0; sampleIndex < samples.length; sampleIndex++) {
    samples[sampleIndex] = Math.random() * 2 - 1;
  }
}

function isStoredSwitchOn(storageKey: string): boolean {
  return readFromLocalStorage(storageKey) !== STORED_SWITCH_OFF;
}

function storeSwitch(storageKey: string, enabled: boolean): void {
  writeToLocalStorageIfAllowed(storageKey, enabled ? STORED_SWITCH_ON : STORED_SWITCH_OFF);
}
