import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { safeReturnUrl } from '../../../core/safe-return-url';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

interface ConsentRequest {
  clientId: string;
  application: string;
  logoUrl: string | null;
  privacyPolicyUrl: string | null;
  termsUrl: string | null;
  scopes: { name: string; displayName: string | null; description: string | null }[];
  /** APIs (RFC 8707 resources) the application asks to reach. */
  resources?: { identifier: string; name: string | null }[] | null;
  alreadyGranted: string[];
}

/** What the standard OpenID Connect scopes let an application see. */
const STANDARD_SCOPES: Record<string, string> = {
  openid: tk('Sign you in with your account'),
  profile: tk('Your name and basic profile'),
  email: tk('Your e-mail address'),
  phone: tk('Your phone number'),
  address: tk('Your postal address'),
  roles: tk('Your roles in the application'),
  offline_access: tk('Keep access while you are not using it'),
};

/**
 * Consent screen of a third-party OpenID Connect application (/consent?tenant=…&returnUrl=<authorize request>): shows
 * what the application asks for; the decision is stored and the browser returns to the authorization request.
 */
@Component({
  selector: 'nx-consent',
  imports: [AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './consent-page.html',
})
export class ConsentPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  readonly tenant = input<string>();
  readonly returnUrl = input<string>();
  protected readonly busy = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly request = signal<ConsentRequest | null>(null);
  protected readonly standard = STANDARD_SCOPES;
  protected readonly newScopes = computed(() => {
    const r = this.request();
    return r ? r.scopes.filter(s => !r.alreadyGranted.includes(s.name)) : [];
  });

  async ngOnInit(): Promise<void> {
    try {
      await this.ctxService.load(this.tenant(), this.returnUrl());
      const query = new URLSearchParams((this.authorizeUrl().split('?')[1] ?? '').split('#')[0]);
      const clientId = query.get('client_id') ?? '';
      const scope = query.get('scope') ?? '';
      const resources = query
        .getAll('resource')
        .map(r => `&resource=${encodeURIComponent(r)}`)
        .join('');
      this.request.set(
        await this.api.get<ConsentRequest>(
          `${API.auth.consent}?client_id=${encodeURIComponent(clientId)}&scope=${encodeURIComponent(scope)}${resources}`,
        ),
      );
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected async decide(allow: boolean): Promise<void> {
    const r = this.request();
    if (!r) return;
    this.busy.set(true);
    try {
      await this.api.post(API.auth.consent, { clientId: r.clientId, scopes: r.scopes.map(s => s.name), allow });
      const url = this.authorizeUrl();
      location.assign(`${url}${url.includes('?') ? '&' : '?'}nexid_consent=${allow ? 'granted' : 'denied'}`);
    } catch (err) {
      this.error.set(problemMessage(err));
      this.busy.set(false);
    }
  }

  /** The authorization request to return to (same origin only). */
  private authorizeUrl(): string {
    return safeReturnUrl(this.returnUrl(), '/account');
  }
}
