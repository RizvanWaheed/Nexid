import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { TenantService } from './tenant.service';
import { AuthStore } from './auth.store';

export const authGuard: CanActivateFn = async (_route, state) => {
  const store = inject(AuthStore);
  const router = inject(Router);
  const tenants = inject(TenantService);
  const me = await store.load();
  if (me) return true;
  return router.createUrlTree(['/login'], {
    queryParams: { returnUrl: state.url, tenant: tenants.slug() ?? undefined },
  });
};
