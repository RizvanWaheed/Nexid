import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Api } from './api';
import { TenantService } from './tenant.service';
import { applyBranding } from './apply-branding';
import { Me } from './models';
import { applyTenantLocales } from './i18n';
import { API } from './api-endpoints';

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly api = inject(Api);
  private readonly tenants = inject(TenantService);
  private pending: Promise<Me | null> | null = null;

  readonly me = signal<Me | null>(null);
  readonly loaded = signal(false);
  readonly isAdmin = computed(() => this.me()?.adminRole === 'TenantAdmin');
  readonly canSeeAdmin = computed(() => ['TenantAdmin', 'Auditor'].includes(this.me()?.adminRole ?? 'None'));
  readonly hasMfa = computed(() => this.me()?.amr.includes('mfa') ?? false);

  load(force = false): Promise<Me | null> {
    if (this.loaded() && !force) return Promise.resolve(this.me());
    if (this.pending) return this.pending;
    const pending = this.api
      .get<Me>(API.account.me)
      .then(me => {
        this.me.set(me);
        this.tenants.set(me.tenant.slug);
        applyBranding(me.tenant.branding, me.tenant.branding.displayName ?? me.tenant.name);
        void applyTenantLocales(
          me.tenant.localization?.defaultLocale,
          me.tenant.localization?.supportedLocales,
          me.locale,
        );
        return me;
      })
      .catch((err: unknown) => {
        if (err instanceof HttpErrorResponse && (err.status === 401 || err.status === 403)) {
          this.me.set(null);
          return null;
        }
        throw err;
      })
      .finally(() => {
        this.loaded.set(true);
        this.pending = null;
      });
    this.pending = pending;
    return pending;
  }

  /**
   * Single Logout: the SAML service ends the session and walks the browser through every SAML service provider that
   * received an assertion in it (front-channel SLO), then lands on the login page.
   */
  async logout(): Promise<void> {
    const slug = this.me()?.tenant.slug ?? this.tenants.slug() ?? '';
    this.me.set(null);
    this.tenants.setActAs(null);
    const done = `/login?tenant=${encodeURIComponent(slug)}&loggedOut=1`;
    if (!slug) {
      await this.api.post(API.session.logout);
      location.assign(done);
      return;
    }
    location.assign(`${API.protocol.samlLogoutStart(slug)}?returnUrl=${encodeURIComponent(done)}`);
  }
}
