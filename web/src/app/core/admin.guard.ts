import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from './auth.store';

export const adminGuard: CanActivateFn = async (_route, state) => {
  const store = inject(AuthStore);
  const router = inject(Router);
  const me = await store.load();
  if (!me) return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
  return store.canSeeAdmin() ? true : router.createUrlTree(['/account']);
};
