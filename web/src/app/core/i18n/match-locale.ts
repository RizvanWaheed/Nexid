import { localeInfo } from './locale-info';

/** Regional and script variants that map onto a supported locale. */
const ALIASES: Record<string, string> = {
  zh: 'zh-Hans',
  'zh-cn': 'zh-Hans',
  'zh-sg': 'zh-Hans',
  'zh-hans-cn': 'zh-Hans',
  zh_hans: 'zh-Hans',
  'zh-tw': 'zh-Hant',
  'zh-hk': 'zh-Hant',
  'zh-mo': 'zh-Hant',
  'zh-hant-tw': 'zh-Hant',
  zh_hant: 'zh-Hant',
  pt: 'pt-BR',
  pt_br: 'pt-BR',
  'pt-pt': 'pt-BR',
  in: 'id',
};

/**
 * Best supported locale for a requested tag (exact, alias, then base language: "fr-CA" → "fr").
 * Returns undefined when nothing matches or the match is not in <paramref name="allowed"/>.
 */
export function matchLocale(requested: string | null | undefined, allowed?: readonly string[]): string | undefined {
  if (!requested) return undefined;
  const tag = requested.trim().replace(/_/g, '-');
  const lower = tag.toLowerCase();
  const candidates = [
    lower,
    ALIASES[lower] ?? '',
    ALIASES[requested.trim().toLowerCase()] ?? '',
    lower.split('-')[0],
    ALIASES[lower.split('-')[0]] ?? '',
  ];
  for (const c of candidates) {
    const info = c ? localeInfo(c) : undefined;
    if (info && (!allowed || allowed.some(a => a.toLowerCase() === info.code.toLowerCase()))) return info.code;
  }
  return undefined;
}
