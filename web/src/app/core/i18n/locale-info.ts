import { LocaleInfo } from './models/locale-info';
import { LOCALES } from './locales';

const BY_CODE = new Map(LOCALES.map(l => [l.code.toLowerCase(), l]));

export function localeInfo(code: string | null | undefined): LocaleInfo | undefined {
  return code ? BY_CODE.get(code.toLowerCase()) : undefined;
}
