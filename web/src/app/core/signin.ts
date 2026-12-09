import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Api } from './api';
import { TenantService } from './tenant.service';
import { isServerUrl } from './is-server-url';
import { safeReturnUrl } from './safe-return-url';
import { EstablishResult } from './models';
import { API } from './api-endpoints';

/** sessionStorage key of the pending (MFA) sign-in token. */
const PENDING_KEY = 'nexid.pending';
/** sessionStorage key of the "keep me signed in" choice, kept until the sign-in completes. */
const REMEMBER_KEY = 'nexid.remember';

/**
 * Browser side of the microservice sign-in protocol:
 *  1. a factor service (password, passkey, federation, LDAP) returns a short-lived signed assertion;
 *  2. the Session service turns it into a session cookie — or answers mfa_required with a pending token;
 *  3. a second-factor service (TOTP, passkey) verifies against the pending token and returns a second assertion.
 * The pending token lives in sessionStorage (tab-scoped, 5-minute lifetime server-side).
 */
@Injectable({ providedIn: 'root' })
export class SignInFlow {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly tenants = inject(TenantService);

  get pendingToken(): string | null {
    try {
      return sessionStorage.getItem(PENDING_KEY);
    } catch {
      return null;
    }
  }

  set pendingToken(value: string | null) {
    try {
      if (value) sessionStorage.setItem(PENDING_KEY, value);
      else sessionStorage.removeItem(PENDING_KEY);
    } catch {
      /* storage unavailable */
    }
  }

  /** "Keep me signed in" chosen on the first step is reused when the second factor completes. */
  get remember(): boolean {
    try {
      return sessionStorage.getItem(REMEMBER_KEY) === '1';
    } catch {
      return false;
    }
  }

  set remember(value: boolean) {
    try {
      sessionStorage.setItem(REMEMBER_KEY, value ? '1' : '0');
    } catch {
      /* storage unavailable */
    }
  }

  /** Exchanges an assertion for a session and routes to the MFA step or the return URL. */
  async establish(assertion: string, returnUrl: string | null | undefined, remember = this.remember): Promise<void> {
    const result = await this.api.post<EstablishResult>(API.session.establish, { assertion, rememberMe: remember });
    if (result.status === 'mfa_required' && result.pendingToken) {
      this.pendingToken = result.pendingToken;
      this.remember = remember;
      await this.router.navigate(['/login/mfa'], {
        queryParams: { tenant: this.tenants.slug(), returnUrl: this.target(returnUrl) },
      });
      return;
    }
    this.pendingToken = null;
    // The organisation's processing purposes the user has not answered yet are asked for before continuing.
    if (await this.hasPendingConsents()) {
      await this.router.navigate(['/privacy-consent'], {
        queryParams: { tenant: this.tenants.slug(), returnUrl: this.target(returnUrl) },
      });
      return;
    }
    this.continue(returnUrl);
  }

  private async hasPendingConsents(): Promise<boolean> {
    try {
      return (await this.api.get<unknown[]>(API.account.consentsPending)).length > 0;
    } catch {
      return false; // privacy module not deployed, or unavailable: never block the sign-in
    }
  }

  target(returnUrl: string | null | undefined): string {
    return safeReturnUrl(returnUrl, '/account');
  }

  continue(returnUrl: string | null | undefined): void {
    const target = this.target(returnUrl);
    if (isServerUrl(target)) location.assign(target);
    else void this.router.navigateByUrl(target);
  }
}
