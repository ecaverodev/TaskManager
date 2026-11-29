export const DISPLAY_DATE_FORMAT = 'MM/dd/yyyy';

export const DISPLAY_DATE_TIME_FORMAT = 'MM/dd/yyyy HH:mm';

export const DATE_PICKER_DISPLAY_FORMAT = 'mm/dd/yy';

export const LANGUAGE_INDEPENDENT_FORMAT_LOCALE = 'en-US';

const ISO_DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;

export function toLocalDate(value: string | Date): Date {
  if (value instanceof Date) return value;
  const isoDateParts = ISO_DATE_ONLY_PATTERN.exec(value);
  if (!isoDateParts) return new Date(value);
  const [, year, month, day] = isoDateParts.map(Number);
  return new Date(year, month - 1, day);
}
