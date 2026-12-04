import { Pipe, PipeTransform } from '@angular/core';
import { intlLocale, t } from '../core/i18n';

/** Relative time in the UI language ("3 hours ago", "vor 3 Stunden", "3 小时前"). */
@Pipe({ name: 'ago', pure: false })
export class AgoPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    if (!value) return t('never');
    const seconds = Math.round((new Date(value).getTime() - Date.now()) / 1000);
    const s = Math.abs(seconds);
    if (s < 30) return t(seconds > 0 ? 'in a moment' : 'just now');
    const [n, unit]: [number, Intl.RelativeTimeFormatUnit] =
      s < 3600
        ? [Math.round(seconds / 60), 'minute']
        : s < 86400
          ? [Math.round(seconds / 3600), 'hour']
          : [Math.round(seconds / 86400), 'day'];
    if (s < 60) return new Intl.RelativeTimeFormat(intlLocale(), { numeric: 'auto' }).format(seconds, 'second');
    return new Intl.RelativeTimeFormat(intlLocale(), { numeric: 'auto' }).format(n, unit);
  }
}
