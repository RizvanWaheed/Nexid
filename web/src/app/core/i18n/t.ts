import { catalog } from './catalog';

/**
 * Runtime translation (gettext style): the English source text is the key. Catalogs live in `/i18n/<locale>.json`
 * as `{ "English text": "Translation" }`; anything missing falls back to English, so a partially translated language
 * is always usable. Placeholders are written `{name}` and filled from the params object.
 *
 * Module-level state (not a DI service) so `t()` can be used from pipes, components, guards and plain functions.
 */

/** Translates English source text into the current locale, then fills `{placeholders}`. */
export function t(text: string | null | undefined, params?: Record<string, unknown> | null): string {
  if (text == null) return '';
  const map = catalog();
  const translated = (Object.hasOwn(map, text) && map[text]) || text;
  return params
    ? translated.replace(/\{(\w+)\}/g, (m, name: string) => (name in params ? String(params[name] ?? '') : m))
    : translated;
}
