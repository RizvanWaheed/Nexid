import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { PlatformModules } from '../../../core/platform-modules.service';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { DomainRoute } from '../models/domain-routes.domain-route';
import { Provider } from '../models/providers.provider';
import { SamlIdp } from '../models/saml-idps.idp';

interface ProviderOption {
  kind: 'oidc' | 'saml';
  id: string;
  name: string;
}

/**
 * Home-realm discovery: users who type an address in a routed domain go straight to the company's identity provider.
 * The domain is proven with a DNS TXT record before the route is used.
 */
@Component({
  selector: 'nx-domain-routes',
  imports: [FormsModule, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './domain-routes.html',
})
export class DomainRoutes implements OnInit {
  private readonly api = inject(Api);
  private readonly modules = inject(PlatformModules);
  protected readonly store = inject(AuthStore);
  protected readonly routes = signal<DomainRoute[]>([]);
  protected readonly providers = signal<ProviderOption[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected draft = { domain: '', provider: '', includeSubdomains: false, forceSso: false };

  async ngOnInit(): Promise<void> {
    await this.refresh();
    const [oidc, saml] = await Promise.all([
      this.modules.has('federation')
        ? this.api.get<Provider[]>(API.admin.identityProviders).catch(() => [])
        : Promise.resolve([]),
      this.modules.has('saml')
        ? this.api.get<SamlIdp[]>(API.admin.samlIdentityProviders).catch(() => [])
        : Promise.resolve([]),
    ]);
    this.providers.set([
      ...oidc.filter(p => p.enabled).map(p => ({ kind: 'oidc' as const, id: p.id, name: p.displayName })),
      ...saml
        .filter(p => p.settings.enabled)
        .map(p => ({ kind: 'saml' as const, id: p.id, name: `${p.settings.displayName} (SAML)` })),
    ]);
  }

  private async refresh(): Promise<void> {
    try {
      this.routes.set(await this.api.get<DomainRoute[]>(API.admin.domainRoutes));
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  private option(key: string): ProviderOption | undefined {
    return this.providers().find(p => `${p.kind}:${p.id}` === key);
  }

  protected add(): Promise<void> {
    const p = this.option(this.draft.provider);
    if (!p) return Promise.resolve();
    return this.run(async () => {
      await this.api.post(API.admin.domainRoutes, {
        domain: this.draft.domain,
        providerKind: p.kind,
        providerId: p.id,
        includeSubdomains: this.draft.includeSubdomains,
        forceSso: this.draft.forceSso,
      });
      this.draft = { domain: '', provider: '', includeSubdomains: false, forceSso: false };
    }, tk('Domain added. Create the DNS record, then verify it.'));
  }

  protected update(r: DomainRoute, changes: Partial<DomainRoute>): Promise<void> {
    const next = { ...r, ...changes };
    return this.run(
      () =>
        this.api.put(API.admin.domainRoute(r.id), {
          domain: next.domain,
          providerKind: next.providerKind,
          providerId: next.providerId,
          includeSubdomains: next.includeSubdomains,
          forceSso: next.forceSso,
        }),
      tk('Saved.'),
    );
  }

  protected async verify(r: DomainRoute): Promise<void> {
    await this.run(async () => {
      const v = await this.api.post<DomainRoute>(API.admin.domainRouteVerify(r.id));
      if (!v.verifiedAt)
        throw new Error(t('The TXT record was not found yet. DNS changes can take a while to appear.'));
    }, tk('The domain is verified.'));
  }

  protected remove(r: DomainRoute): Promise<void> {
    if (!confirm(t('Stop routing {domain}?', { domain: r.domain }))) return Promise.resolve();
    return this.run(() => this.api.delete(API.admin.domainRoute(r.id)), tk('Removed.'));
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
    await this.refresh();
  }
}
