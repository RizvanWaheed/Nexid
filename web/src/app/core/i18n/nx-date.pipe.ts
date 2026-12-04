import { Pipe, PipeTransform } from '@angular/core';
import { intlLocale } from './intl-locale';

const FORMATS: Record<string, Intl.DateTimeFormatOptions> = {
  short: { dateStyle: 'short', timeStyle: 'short' },
  medium: { dateStyle: 'medium', timeStyle: 'medium' },
  long: { dateStyle: 'long', timeStyle: 'short' },
  shortDate: { dateStyle: 'short' },
  mediumDate: { dateStyle: 'medium' },
  longDate: { dateStyle: 'long' },
  shortTime: { timeStyle: 'short' },
  mediumTime: { timeStyle: 'medium' },
};

/** Locale-aware replacement for Angular's `date` pipe (Intl, no locale data bundles): `{{ when | nxDate: 'mediumDate' }}`. */
@Pipe({ name: 'nxDate', pure: false })
export class NxDatePipe implements PipeTransform {
  transform(value: string | number | Date | null | undefined, format = 'mediumDate'): string {
    if (value == null || value === '') return '';
    const date = value instanceof Date ? value : new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    return new Intl.DateTimeFormat(intlLocale(), FORMATS[format] ?? FORMATS['mediumDate']).format(date);
  }
}
