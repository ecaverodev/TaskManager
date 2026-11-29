import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

export const IrisThemePreset = definePreset(Aura, {
  semantic: {
    primary: {
      50:  '#f4f3ff',
      100: '#ebe9fe',
      200: '#d9d5fd',
      300: '#bdb4fb',
      400: '#9b8cf7',
      500: '#7c6af1',
      600: '#6a4fe6',
      700: '#5a3fcc',
      800: '#4a35a5',
      900: '#3e3083',
      950: '#251c4d',
    },
    colorScheme: {
      light: {
        surface: {
          0:   '#ffffff',
          50:  '#f7f6fb',
          100: '#efedf7',
          200: '#e2dfee',
          300: '#cdc9de',
          400: '#a9a4c0',
          500: '#85809e',
          600: '#67627f',
          700: '#4f4a66',
          800: '#37334b',
          900: '#242036',
          950: '#16131f',
        },
        primary: {
          color:         '{primary.600}',
          contrastColor: '#ffffff',
          hoverColor:    '{primary.700}',
          activeColor:   '{primary.800}',
        },
        highlight: {
          background:      '{primary.50}',
          focusBackground: '{primary.100}',
          color:           '{primary.700}',
          focusColor:      '{primary.800}',
        },
        text: {
          color:           '#221d3a',
          hoverColor:      '#16131f',
          mutedColor:      '{surface.500}',
          hoverMutedColor: '{surface.600}',
        },
      },
      dark: {
        surface: {
          0:   '#ffffff',
          50:  '#f4f3f8',
          100: '#e4e2ee',
          200: '#c9c5da',
          300: '#a29dba',
          400: '#8a84a6',
          500: '#635d7c',
          600: '#4b4663',
          700: '#38344d',
          800: '#28243a',
          900: '#1c192b',
          950: '#13111e',
        },
        primary: {
          color:         '{primary.400}',
          contrastColor: '#13111e',
          hoverColor:    '{primary.300}',
          activeColor:   '{primary.200}',
        },
        highlight: {
          background:      'color-mix(in srgb, {primary.400}, transparent 84%)',
          focusBackground: 'color-mix(in srgb, {primary.400}, transparent 76%)',
          color:           'rgba(255,255,255,.87)',
          focusColor:      'rgba(255,255,255,.87)',
        },
        text: {
          color:           '#ece9f7',
          hoverColor:      '#ffffff',
          mutedColor:      '{surface.400}',
          hoverMutedColor: '{surface.300}',
        },
      },
    },
  },
});
