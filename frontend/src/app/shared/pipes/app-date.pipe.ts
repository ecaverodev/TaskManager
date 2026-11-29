import { formatDate } from '@angular/common';
import { Pipe, PipeTransform } from '@angular/core';
import {
  DISPLAY_DATE_FORMAT,
  DISPLAY_DATE_TIME_FORMAT,
  LANGUAGE_INDEPENDENT_FORMAT_LOCALE,
  toLocalDate,
} from '../../core/formatting/date-formats';

@Pipe({ name: 'appDate' })
export class AppDatePipe implements PipeTransform {
  transform(value: string | Date | null | undefined): string {
    return value ? formatDate(toLocalDate(value), DISPLAY_DATE_FORMAT, LANGUAGE_INDEPENDENT_FORMAT_LOCALE) : '';
  }
}

@Pipe({ name: 'appDateTime' })
export class AppDateTimePipe implements PipeTransform {
  transform(value: string | Date | null | undefined): string {
    return value ? formatDate(toLocalDate(value), DISPLAY_DATE_TIME_FORMAT, LANGUAGE_INDEPENDENT_FORMAT_LOCALE) : '';
  }
}
