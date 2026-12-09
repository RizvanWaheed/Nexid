import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { tap } from 'rxjs';
import { inject } from '@angular/core';
import { TenantService } from './tenant.service';
import { API } from './api-endpoints';

export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith(API.prefixes.api)) return next(req);
  const tenants = inject(TenantService);
  let headers = req.headers.set('X-Nexid-Csrf', '1');
  const slug = tenants.slug();
  if (slug && (req.url.startsWith(API.prefixes.auth) || req.url.startsWith(API.prefixes.onboarding)))
    headers = headers.set('X-Tenant', slug);
  const actAs = tenants.actAs();
  if (actAs && req.url.startsWith(API.prefixes.admin)) headers = headers.set('X-Nexid-Act-As', actAs);
  return next(req.clone({ headers })).pipe(tap({ error: err => followResidency(err) }));
};

/**
 * Data residency: an organisation served by another region's installation answers 421 with that region's origin. The
 * browser moves there, keeping the page, so the user signs in where the organisation's data is.
 */
export function followResidency(err: unknown, current: Location = globalThis.location): boolean {
  if (!(err instanceof HttpErrorResponse) || err.status !== 421) return false;
  const body = err.error as { code?: string; location?: string | null } | null;
  if (body?.code !== 'data_residency' || !body.location) return false;
  let target: URL;
  try {
    target = new URL(current.pathname + current.search + current.hash, body.location);
  } catch {
    return false;
  }
  if (target.protocol !== 'https:' || target.origin === current.origin) return false;
  current.assign(target.toString());
  return true;
}
