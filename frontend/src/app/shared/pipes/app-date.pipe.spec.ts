import { AppDatePipe, AppDateTimePipe } from './app-date.pipe';

describe('AppDatePipe', () => {
  const pipe = new AppDatePipe();

  it('formats API dates (yyyy-MM-dd) as MM/DD/YYYY', () => {
    expect(pipe.transform('2026-11-27')).toBe('11/27/2026');
    expect(pipe.transform('2026-01-05')).toBe('01/05/2026');
  });

  it('reads date-only values as local dates, so the day never shifts', () => {
    expect(pipe.transform('2026-11-27')).toBe('11/27/2026');
  });

  it('accepts Date objects', () => {
    expect(pipe.transform(new Date(2026, 11, 31))).toBe('12/31/2026');
  });

  it('returns an empty string for missing values', () => {
    expect(pipe.transform(null)).toBe('');
    expect(pipe.transform(undefined)).toBe('');
  });
});

describe('AppDateTimePipe', () => {
  const pipe = new AppDateTimePipe();

  it('formats as MM/DD/YYYY HH:mm (24-hour)', () => {
    expect(pipe.transform(new Date(2026, 10, 27, 14, 5))).toBe('11/27/2026 14:05');
  });

  it('shows UTC timestamps from the API in local time', () => {
    const utcTimestamp = '2026-11-27T12:00:00Z';
    const localTime    = new Date(utcTimestamp);
    const twoDigits    = (value: number) => String(value).padStart(2, '0');
    const expected = `11/${twoDigits(localTime.getDate())}/2026 ${twoDigits(localTime.getHours())}:00`;
    expect(pipe.transform(utcTimestamp)).toBe(expected);
  });

  it('returns an empty string for missing values', () => {
    expect(pipe.transform(null)).toBe('');
  });
});
