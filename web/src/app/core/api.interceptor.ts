import { HttpInterceptorFn } from '@angular/common/http';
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
  return next(req.clone({ headers }));
};
