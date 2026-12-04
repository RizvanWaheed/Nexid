/**
 * Languages offered by Nexid: English (default, source language) plus the 25 languages Keycloak ships translations
 * for (https://www.keycloak.org/translations). Codes are BCP 47; Keycloak's `zh_Hans`, `zh_Hant` and `pt_BR` are
 * `zh-Hans`, `zh-Hant` and `pt-BR` here, and those aliases are accepted on input.
 */
export interface LocaleInfo {
  /** BCP 47 tag used in URLs (`ui_locales`), profiles, tenant settings and catalog file names. */
  readonly code: string;
  /** Name in the language itself, shown in the language picker. */
  readonly native: string;
  /** English name, for administrators. */
  readonly english: string;
  readonly dir: 'ltr' | 'rtl';
}
