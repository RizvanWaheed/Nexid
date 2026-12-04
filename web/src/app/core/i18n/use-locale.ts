import { DEFAULT_LOCALE } from './default-locale';
import { localeInfo } from './locale-info';
import { matchLocale } from './match-locale';
import { STORAGE_KEY } from './storage-key';
import { current } from './current';
import { catalog } from './catalog';
import { allowed } from './allowed';
import { API } from '../api-endpoints';

const loaded = new Map<string, Readonly<Record<string, string>>>();

async function fetchCatalog(code: string): Promise<Readonly<Record<string, string>>> {
  if (code === DEFAULT_LOCALE) return {};
  const cached = loaded.get(code);
  if (cached) return cached;
  try {
    const response = await fetch(API.i18n.catalog(code), { cache: 'force-cache' });
    const data = response.ok ? ((await response.json()) as Record<string, string>) : {};
    loaded.set(code, data);
    return data;
  } catch {
    return {};
  }
}

function apply(code: string): void {
  const info = localeInfo(code)!;
  document.documentElement.lang = info.code;
  document.documentElement.dir = info.dir;
}

/** Switches the UI language (loads its catalog first, so the switch is atomic). */
export async function useLocale(code: string, persist = true): Promise<void> {
  const resolved = matchLocale(code, allowed()) ?? DEFAULT_LOCALE;
  const data = await fetchCatalog(resolved);
  catalog.set(data);
  current.set(resolved);
  apply(resolved);
  if (persist) {
    try {
      localStorage.setItem(STORAGE_KEY, resolved);
    } catch {
      /* private mode */
    }
  }
}
