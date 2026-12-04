import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { ProviderKind } from '../../../core/models';
import { AlertBox } from '../../../shared/ui';
import { Provider } from '../models/providers.provider';
import { TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { environment } from '../../../../environments/environment';

const BLANK = {
  kind: 'Google' as ProviderKind,
  displayName: 'Google',
  clientId: '',
  clientSecret: '',
  scopes: '',
  authority: '',
  appleTeamId: '',
  appleKeyId: '',
  applePrivateKey: '',
  enabled: true,
  autoProvision: true,
  autoLinkByVerifiedEmail: true,
  defaultGroupId: null as string | null,
};

const HELP: Record<ProviderKind, string> = {
  Google: tk('Google Cloud Console → APIs & Services → Credentials → OAuth client ID (Web application).'),
  GitHub: tk('GitHub → Settings → Developer settings → OAuth Apps. E-mail is read from the verified primary address.'),
  Microsoft: tk('Entra ID → App registrations. Tenant: "common", "organizations", "consumers" or your directory ID.'),
  Apple: tk('Apple Developer → Identifiers → Services ID (client id) and a Sign in with Apple key (.p8).'),
  Oidc: tk('Any OpenID Connect provider (Okta, Keycloak, ADFS, Ping, Auth0…). Requires the Pro plan or higher.'),
};

@Component({
  selector: 'nx-providers',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './providers-page.html',
  styleUrl: './providers-page.scss',
})
export class ProvidersPage implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly help = HELP;
  protected readonly providers = signal<Provider[]>([]);
  protected readonly groups = signal<{ id: string; name: string }[]>([]);
  protected readonly callback = signal('');
  protected readonly editing = signal(false);
  protected readonly editId = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form = { ...BLANK };

  async ngOnInit(): Promise<void> {
    const [providers, cb, groups] = await Promise.all([
      this.api.get<Provider[]>(API.admin.identityProviders),
      this.api.get<{ redirectUri: string }>(API.admin.identityProviderCallbackUri),
      this.api.get<{ id: string; name: string }[]>(API.admin.groups),
    ]);
    this.providers.set(providers);
    this.callback.set(cb.redirectUri);
    this.groups.set(groups);
  }

  protected labelFor(kind: ProviderKind): string {
    return kind === 'Oidc' ? t('Company SSO') : kind;
  }

  protected startNew(): void {
    this.form = { ...BLANK };
    this.editId.set(null);
    this.editing.set(true);
  }

  protected edit(p: Provider): void {
    this.form = {
      ...BLANK,
      kind: p.kind,
      displayName: p.displayName,
      clientId: p.clientId,
      scopes: p.scopes ?? '',
      authority: p.authority ?? '',
      appleTeamId: p.appleTeamId ?? '',
      appleKeyId: p.appleKeyId ?? '',
      enabled: p.enabled,
      autoProvision: p.autoProvision,
      autoLinkByVerifiedEmail: p.autoLinkByVerifiedEmail,
      defaultGroupId: p.defaultGroupId,
    };
    this.editId.set(p.id);
    this.editing.set(true);
  }

  protected async save(): Promise<void> {
    const body = {
      ...this.form,
      clientSecret: this.form.clientSecret || null,
      applePrivateKey: this.form.applePrivateKey || null,
      scopes: this.form.scopes || null,
      authority: this.form.authority || null,
    };
    try {
      const id = this.editId();
      if (id) await this.api.put(API.admin.identityProvider(id), body);
      else await this.api.post(API.admin.identityProviders, body);
      this.editing.set(false);
      this.ok.set(true);
      this.message.set(tk('Provider saved. It now appears on the login page.'));
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected async remove(p: Provider): Promise<void> {
    if (
      !confirm(
        t('Delete {displayName}? {linkedUsers} linked login(s) will be removed.', {
          displayName: p.displayName,
          linkedUsers: p.linkedUsers,
        }),
      )
    )
      return;
    await this.api.delete(API.admin.identityProvider(p.id));
    await this.ngOnInit();
  }
}
