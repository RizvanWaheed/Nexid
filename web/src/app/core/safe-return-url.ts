export function safeReturnUrl(url: string | null | undefined, fallback = '/account'): string {
  if (!url || !url.startsWith('/') || url.startsWith('//') || url.startsWith('/\\')) return fallback;
  return url;
}
