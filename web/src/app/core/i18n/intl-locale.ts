import { current } from './current';

/** Intl tag for formatting (dates, numbers, relative time). */
export function intlLocale(): string {
  return current();
}
