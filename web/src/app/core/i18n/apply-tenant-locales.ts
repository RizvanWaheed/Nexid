import { DEFAULT_LOCALE } from './default-locale';
import { LOCALES } from './locales';
import { matchLocale } from './match-locale';
import { current } from './current';
import { allowed } from './allowed';
import { useLocale } from './use-locale';

/**
 * Applies a tenant's language settings: restricts the picker to its supported locales and falls back to its default
 * when the current choice is not offered. A user's own preference (profile locale) wins when supported.
 */
export async function applyTenantLocales(
  defaultLocale: string | null | undefined,
  supported: readonly string[] | null | undefined,
  userLocale?: string | null,
): Promise<void> {
  const list = supported?.length
    ? supported.map(s => matchLocale(s)).filter((s): s is string => !!s)
    : LOCALES.map(l => l.code);
  if (!list.length) list.push(DEFAULT_LOCALE);
  allowed.set(list);
  const preferred =
    matchLocale(userLocale, list) ?? matchLocale(current(), list) ?? matchLocale(defaultLocale, list) ?? list[0];
  if (preferred !== current()) await useLocale(preferred, false);
}
