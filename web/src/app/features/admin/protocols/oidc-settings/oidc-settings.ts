import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../../core/api';
import { problemMessage } from '../../../../core/problem-message';
import { AuthStore } from '../../../../core/auth.store';
import { ApplicationKind } from '../../../../core/models';
import { AlertBox, WordsPipe } from '../../../../shared/ui';
import { AUTHORIZATION_SCOPES } from '../models/authorization-scopes';
import { AuthorizationScope } from '../models/authorization-scope';
import { OAuthSettings } from '../models/oauth-settings';
import { isNotFound } from '../is-not-found';
import { lines } from '../lines';
import { TranslatePipe, t, tk } from '../../../../core/i18n';
import { API } from '../../../../core/api-endpoints';
import { publicEndpoints } from '../../../../core/public-endpoints';

/** OIDC / OAuth 2.0 client registration (OAuth 2.0 service). */
@Component({
  selector: 'nx-oidc-settings',
  imports: [FormsModule, AlertBox, WordsPipe, TranslatePipe],
  templateUrl: './oidc-settings.html',
  styleUrl: './oidc-settings.scss',
})
export class OidcSettings implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  readonly appId = input.required<string>();
  readonly machine = input(false);
  readonly changed = output<void>();
  protected readonly endpoints = publicEndpoints();
  protected readonly settings = signal<OAuthSettings | null>(null);
  protected readonly loaded = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly secret = signal<string | null>(null);
  protected kind: ApplicationKind = 'Web';
  protected form = {
    redirects: '',
    postLogout: '',
    allowRefreshTokens: true,
    allowDeviceFlow: false,
    authz: OidcSettings.authzFlags([]),
  };

  private static authzFlags(scopes: AuthorizationScope[]): Record<AuthorizationScope, boolean> {
    return Object.fromEntries(AUTHORIZATION_SCOPES.map(s => [s, scopes.includes(s)])) as Record<
      AuthorizationScope,
      boolean
    >;
  }

  private authorizationScopes(): AuthorizationScope[] {
    return AUTHORIZATION_SCOPES.filter(s => this.form.authz[s]);
  }

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private url(path = ''): string {
    return API.admin.appOAuth(this.appId(), path);
  }

  private async load(): Promise<void> {
    try {
      const s = await this.api.get<OAuthSettings>(this.url());
      this.settings.set(s);
      this.form = {
        redirects: s.redirectUris.join('\n'),
        postLogout: s.postLogoutRedirectUris.join('\n'),
        allowRefreshTokens: s.allowRefreshTokens,
        allowDeviceFlow: s.allowDeviceFlow,
        authz: OidcSettings.authzFlags(s.authorizationScopes ?? []),
      };
    } catch (err) {
      if (!isNotFound(err)) this.fail(err);
      this.settings.set(null);
    }
    this.loaded.set(true);
  }

  protected async save(): Promise<void> {
    await this.run(
      () =>
        this.api.put(this.url(), {
          redirectUris: lines(this.form.redirects),
          postLogoutRedirectUris: lines(this.form.postLogout),
          allowRefreshTokens: this.form.allowRefreshTokens,
          allowDeviceFlow: this.form.allowDeviceFlow,
          authorizationScopes: this.authorizationScopes(),
        }),
      tk('Client settings saved.'),
    );
  }

  protected async register(): Promise<void> {
    await this.run(async () => {
      const kind: ApplicationKind = this.machine() ? 'Machine' : this.kind;
      const r = await this.api.post<{ clientId: string; clientSecret: string | null }>(this.url(), {
        kind,
        redirectUris: this.machine() ? [] : lines(this.form.redirects),
        postLogoutRedirectUris: this.machine() ? [] : lines(this.form.postLogout),
        allowRefreshTokens: !this.machine(),
        allowDeviceFlow: false,
      });
      this.secret.set(r.clientSecret);
    }, tk('Client registered. Copy the secret now — it is not shown again.'));
  }

  protected async rotate(): Promise<void> {
    if (!confirm(t('Rotate the client secret? The current secret stops working immediately.'))) return;
    await this.run(
      async () => this.secret.set((await this.api.post<{ clientSecret: string }>(this.url('/secret'))).clientSecret),
      tk('Secret rotated. Copy it now — it will not be shown again.'),
    );
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.load();
      this.changed.emit();
    } catch (err) {
      this.fail(err);
    }
  }

  private fail(err: unknown): void {
    this.ok.set(false);
    this.message.set(problemMessage(err));
  }
}
