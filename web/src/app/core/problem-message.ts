import { HttpErrorResponse } from '@angular/common/http';
import { t, tk } from './i18n';

/** Extracts a human-readable message from an RFC 7807 problem response. */
export function problemMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    const body = err.error as { title?: string; errors?: Record<string, string[]>; code?: string } | null;
    if (body?.errors && Object.keys(body.errors).length) return Object.values(body.errors).flat().join(' ');
    if (body?.title) return body.title;
    if (err.status === 0) return tk('The server could not be reached.');
    if (err.status === 429) return tk('Too many attempts. Please wait a minute and try again.');
    return t('Request failed ({status}).', { status: err.status });
  }
  if (err instanceof DOMException && err.name === 'NotAllowedError')
    return tk('The security-key prompt was cancelled or timed out.');
  return err instanceof Error ? err.message : tk('Something went wrong.');
}
