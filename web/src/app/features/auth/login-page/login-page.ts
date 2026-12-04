import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { TenantService } from '../../../core/tenant.service';
import { problemCode } from '../../../core/problem-code';
import { problemMessage } from '../../../core/problem-message';
import { AssertionResult, CeremonyOptions } from '../../../core/models';
import { SignInFlow } from '../../../core/signin';
import { getAssertion } from '../../../core/get-assertion';
import { webauthnSupported } from '../../../core/webauthn-supported';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

const ERRORS: Record<string, string> = {
  external_denied: tk('Sign-in was cancelled at the identity provider.'),
  external_failed: tk('The identity provider response could not be verified.'),
  external_state: tk('Your sign-in attempt expired. Please try again.'),
  no_account: tk('No account is linked to that identity. Ask your administrator for access.'),
  account_exists_link_required: tk(
    'An account with this e-mail exists. Sign in with your password, then link the provider from your security settings.',
  ),
  account_inactive: tk('This account is not active.'),
  plan_limit: tk('This organisation has reached its identity limit.'),
  provider_disabled: tk('That identity provider is no longer available.'),
  kerberos_unavailable: tk('Windows sign-in is not available on this device or network. Sign in another way.'),
  kerberos_realm: tk('Your Windows domain is not connected to this organisation.'),
  kerberos_unsupported: tk('Only Kerberos is supported for Windows sign-in (not NTLM).'),
  saml_no_email: tk('The identity provider did not send an e-mail address.'),
  mfa_expired: tk('Your verification step expired. Please sign in again.'),
  tenant: tk('This organisation is not available.'),
};

@Component({
  selector: 'nx-login',
  imports: [FormsModule, RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage implements OnInit {
  protected readonly endpoints = API;
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  private readonly flow = inject(SignInFlow);
  private readonly tenants = inject(TenantService);

  readonly tenant = input<string>();
  readonly returnUrl = input<string>();
  readonly force = input<string>();
  readonly error = signal<string | null>(null);
  readonly loggedOut = input<string>();
  readonly errorCode = input<string | undefined>(undefined, { alias: 'error' });

  protected readonly busy = signal(false);
  protected readonly passkeysSupported = webauthnSupported();
  protected tenantInput = '';
  protected username = '';
  protected password = '';
  protected remember = false;

  async ngOnInit(): Promise<void> {
    const code = this.errorCode();
    if (code) this.error.set(ERRORS[code] ?? 'Sign-in failed.');
    await this.loadContext(this.tenant() ?? this.tenants.slug());
  }

  private async loadContext(slug: string | null | undefined): Promise<void> {
    this.busy.set(true);
    try {
      const ctx = await this.ctxService.load(slug, this.returnUrl());
      // Already signed in to this tenant (and not forced to re-authenticate): continue straight away.
      if (ctx?.authenticated && !this.force()) this.continue();
    } catch (err) {
      this.ctxService.context.set(null);
      this.tenants.set(null);
      if (slug)
        this.error.set(problemCode(err) === 'validation_failed' ? tk('Organisation not found.') : problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected async chooseTenant(): Promise<void> {
    this.error.set(null);
    await this.loadContext(this.tenantInput);
  }

  protected switchTenant(): void {
    this.tenants.set(null);
    this.ctxService.context.set(null);
  }

  protected async login(): Promise<void> {
    // Password service: local credential, or LDAP bind for directory-sourced users.
    await this.run(() =>
      this.api.post<AssertionResult>(API.auth.passwordVerify, { username: this.username, password: this.password }),
    );
  }

  protected async passkey(): Promise<void> {
    await this.run(async () => {
      const { flowId, options } = await this.api.post<CeremonyOptions>(API.auth.passkeyOptions, {
        username: this.username || null,
      });
      const credential = await getAssertion(options);
      return this.api.post<AssertionResult>(API.auth.passkeyVerify, { flowId, credential });
    });
  }

  /** Redirect-based methods (social, OIDC/SAML federation, Kerberos) start at a server route that returns to /login/complete. */
  protected startUrl(path: string): string {
    const slug = this.ctxService.context()?.tenant.slug ?? '';
    return `${path}${path.includes('?') ? '&' : '?'}tenant=${encodeURIComponent(slug)}&returnUrl=${encodeURIComponent(this.target())}`;
  }

  private async run(action: () => Promise<AssertionResult>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const { assertion } = await action();
      await this.flow.establish(assertion, this.returnUrl(), this.remember);
    } catch (err) {
      this.error.set(problemMessage(err));
      this.password = '';
    } finally {
      this.busy.set(false);
    }
  }

  private target(): string {
    return this.flow.target(this.returnUrl());
  }

  private continue(): void {
    this.flow.continue(this.returnUrl());
  }
}
