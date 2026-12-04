import { inject, Injectable, signal } from '@angular/core';
import { Api } from '../../core/api';
import { TenantService } from '../../core/tenant.service';
import { applyBranding } from '../../core/apply-branding';
import { AuthContext } from '../../core/models';
import { applyTenantLocales, t } from '../../core/i18n';
import { API } from '../../core/api-endpoints';

/** Loads tenant branding + enabled login methods for the hosted login pages. */
@Injectable({ providedIn: 'root' })
export class AuthContextService {
  private readonly api = inject(Api);
  private readonly tenants = inject(TenantService);
  readonly context = signal<AuthContext | null>(null);

  async load(tenant: string | null | undefined, returnUrl?: string | null): Promise<AuthContext | null> {
    if (tenant) this.tenants.set(tenant);
    if (!this.tenants.slug()) {
      this.context.set(null);
      return null;
    }
    const ctx = await this.api.get<AuthContext>(API.auth.context, { returnUrl: returnUrl ?? undefined });
    await applyTenantLocales(ctx.localization?.defaultLocale, ctx.localization?.supportedLocales);
    this.context.set(ctx);
    applyBranding(
      ctx.branding,
      ctx.branding.loginTitle ?? t('Sign in · {name}', { name: ctx.branding.displayName ?? ctx.tenant.name }),
    );
    return ctx;
  }
}
