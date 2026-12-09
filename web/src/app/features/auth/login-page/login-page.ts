import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { TenantService } from '../../../core/tenant.service';
import { problemCode } from '../../../core/problem-code';
import { problemMessage } from '../../../core/problem-message';
import { AssertionResult, CeremonyOptions, biometricModality } from '../../../core/models';
import { captureForm } from '../../../core/capture-form';
import { SignInFlow } from '../../../core/signin';
import { getAssertion } from '../../../core/get-assertion';
import { webauthnSupported } from '../../../core/webauthn-supported';
import { AlertBox } from '../../../shared/ui';
import { BiometricCapture } from '../../../shared/biometric-capture/biometric-capture';
import { BiometricCaptured } from '../../../shared/biometric-captured';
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
  invalid_link: tk('This sign-in link is invalid, used or expired. Ask for a new one.'),
};

/** sessionStorage key of the passwordless e-mail flow (flow id and the secret a same-browser link is redeemed with). */
export const EMAIL_FLOW_KEY = 'nexid.emailFlow';

@Component({
  selector: 'nx-login',
  imports: [FormsModule, RouterLink, AuthLayout, AlertBox, BiometricCapture, TranslatePipe],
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
  /** Identifier-first sign-in (e-mail domains routed to identity providers): the address is asked for first. */
  protected readonly identified = signal(false);
  /** Passwordless e-mail in progress: a link was sent (check the inbox) or a code is awaited. */
  protected readonly emailFlow = signal<{ flowId: string; mode: 'link' | 'code'; resendAfter: number } | null>(null);
  protected emailCode = '';
  /** Biometric sign-in in progress: with a login (1:1) or without (identify-only, 1:N). */
  protected readonly biometric = signal<{ modality: string; mode: 'verify' | 'identify' } | null>(null);
  protected readonly modalityLabel = (slug: string): string => biometricModality(slug).label;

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
      if (ctx?.authenticated && !this.force()) {
        this.continue();
        return;
      }
      // The application named the user (OpenID Connect login_hint): fill it in and, when e-mail domains are routed to
      // identity providers, go straight to the user's one.
      const hint = loginHint(this.returnUrl());
      if (hint && ctx) {
        this.username = hint;
        if (ctx.methods.domainRouting && hint.includes('@')) await this.identify();
      }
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

  /** Identifier-first: send users of a routed e-mail domain straight to their identity provider. */
  protected async identify(): Promise<void> {
    const email = this.username.trim();
    if (!email) return;
    this.busy.set(true);
    this.error.set(null);
    try {
      const route = await this.api.post<{ startPath: string | null; providerName: string | null; forceSso: boolean }>(
        API.auth.discover,
        { email },
      );
      if (route.startPath) {
        location.assign(`${this.startUrl(route.startPath)}&login_hint=${encodeURIComponent(email)}`);
        return;
      }
      this.identified.set(true);
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected changeIdentity(): void {
    this.identified.set(false);
    this.emailFlow.set(null);
    this.password = '';
  }

  /** Passwordless: e-mail a single-use sign-in link or a one-time code to the address entered. */
  protected async emailStart(mode: 'link' | 'code'): Promise<void> {
    if (!this.username.trim()) {
      this.error.set(tk('Enter your e-mail address first.'));
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      const r = await this.api.post<{ flowId: string; flowSecret: string; resendAfterSeconds: number }>(
        API.auth.emailStart,
        {
          login: this.username.trim(),
          mode,
          returnUrl: this.target(),
          locale: document.documentElement.lang || null,
        },
      );
      try {
        sessionStorage.setItem(EMAIL_FLOW_KEY, JSON.stringify({ flowId: r.flowId, secret: r.flowSecret }));
      } catch {
        /* storage unavailable: the link still works where same-browser links are not required */
      }
      this.emailCode = '';
      this.emailFlow.set({ flowId: r.flowId, mode, resendAfter: r.resendAfterSeconds });
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected async emailVerify(): Promise<void> {
    const flow = this.emailFlow();
    if (!flow) return;
    await this.run(() =>
      this.api.post<AssertionResult>(API.auth.emailVerify, { flowId: flow.flowId, code: this.emailCode.trim() }),
    );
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

  protected startBiometric(modality: string, mode: 'verify' | 'identify'): void {
    this.error.set(null);
    if (mode === 'verify' && !this.username.trim()) {
      this.error.set(tk('Enter your user name or e-mail first.'));
      return;
    }
    this.biometric.set({ modality, mode });
  }

  protected async biometricCaptured(sample: BiometricCaptured): Promise<void> {
    const b = this.biometric();
    if (!b) return;
    await this.run(() =>
      b.mode === 'verify'
        ? this.api.post<AssertionResult>(
            API.auth.biometricSignIn(b.modality),
            captureForm(sample.images, { login: this.username.trim() }, sample.source),
          )
        : this.api.post<AssertionResult>(
            API.auth.biometricIdentify(b.modality),
            captureForm(sample.images, {}, sample.source),
          ),
    );
    this.biometric.set(null);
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

/** The `login_hint` of the authorization request the page returns to, if any. */
export function loginHint(returnUrl: string | undefined): string | null {
  if (!returnUrl) return null;
  try {
    const hint = new URL(returnUrl, 'https://placeholder.invalid').searchParams.get('login_hint')?.trim();
    return hint && hint.length <= 256 ? hint : null;
  } catch {
    return null;
  }
}
