import { DEFAULT_LOCALE } from './default-locale';
import { matchLocale } from './match-locale';
import { STORAGE_KEY } from './storage-key';
import { useLocale } from './use-locale';

function stored(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY);
  } catch {
    return null;
  }
}

/**
 * Initial language, in order: `ui_locales` / `kc_locale` / `lang` query parameter (OIDC, Keycloak-compatible),
 * the language chosen earlier on this device, the browser's languages, English.
 */
export async function initLocale(): Promise<void> {
  const query = new URLSearchParams(location.search);
  // The OIDC authorize request reaches the login page as returnUrl=/connect/authorize?…&ui_locales=de%20en
  let inner: URLSearchParams | null = null;
  try {
    inner = new URL(query.get('returnUrl') ?? '', location.origin).searchParams;
  } catch {
    /* not a URL */
  }
  const requested = [
    query.get('kc_locale'),
    query.get('lang'),
    inner?.get('kc_locale'),
    ...(query.get('ui_locales') ?? inner?.get('ui_locales') ?? '').split(/\s+/),
  ];
  const fromUrl = requested.map(r => matchLocale(r)).find(Boolean);
  const choice =
    fromUrl ?? matchLocale(stored()) ?? navigator.languages.map(l => matchLocale(l)).find(Boolean) ?? DEFAULT_LOCALE;
  await useLocale(choice, !!fromUrl);
}
