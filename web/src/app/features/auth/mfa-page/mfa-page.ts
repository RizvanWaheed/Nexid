import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { TenantService } from '../../../core/tenant.service';
import { AssertionResult, CeremonyOptions, biometricModality } from '../../../core/models';
import { captureForm } from '../../../core/capture-form';
import { SignInFlow } from '../../../core/signin';
import { createCredential } from '../../../core/create-credential';
import { getAssertion } from '../../../core/get-assertion';
import { webauthnSupported } from '../../../core/webauthn-supported';
import { RecoveryCodes } from '../../../shared/recovery-codes/recovery-codes';
import { TotpEnroll } from '../../../shared/totp-enroll/totp-enroll';
import { TotpEnrolled } from '../../../shared/totp-enrolled';
import { AlertBox } from '../../../shared/ui';
import { BiometricCapture } from '../../../shared/biometric-capture/biometric-capture';
import { BiometricCaptured } from '../../../shared/biometric-captured';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { PendingStatus } from '../models/mfa.pending-status';
import { StepUp } from '../models/mfa.step-up';
import { TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/**
 * Second factor. Two entry points:
 *  • after a first factor, with the pending token issued by the Session service (sessionStorage);
 *  • step-up for an application that requires MFA, when already signed in (POST /api/session/step-up).
 * With no factor enrolled, the user enrols one here; the TOTP/Passkey service then returns the completing assertion.
 */
@Component({
  selector: 'nx-mfa',
  imports: [FormsModule, AuthLayout, AlertBox, TotpEnroll, RecoveryCodes, BiometricCapture, TranslatePipe],
  templateUrl: './mfa-page.html',
  styleUrl: './mfa-page.scss',
})
export class MfaPage implements OnInit, OnDestroy {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly tenants = inject(TenantService);
  private readonly flow = inject(SignInFlow);

  readonly tenant = input<string>();
  readonly returnUrl = input<string>();

  protected readonly labels: Record<string, string> = {
    totp: tk('Use authenticator app'),
    webauthn: tk('Use security key / passkey'),
    recovery: tk('Use a recovery code'),
    push: tk('Approve on my phone'),
    sms: tk('Text me a code'),
    email: tk('E-mail me a code'),
  };
  protected readonly passkeysSupported = webauthnSupported();
  protected readonly status = signal<PendingStatus | null>(null);
  protected readonly choices = signal<string[]>([]);
  protected readonly method = signal<string>('totp');
  protected readonly pendingToken = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly enrollTotp = signal(false);
  protected readonly enrolled = signal<TotpEnrolled | null>(null);
  protected code = '';

  async ngOnInit(): Promise<void> {
    try {
      await this.ctxService.load(this.tenant() ?? this.tenants.slug(), this.returnUrl());
      let token = this.flow.pendingToken;
      if (!token) {
        // Step-up: an existing session needs MFA for this application.
        const stepUp = await this.api.post<StepUp>(API.session.stepUp);
        if (stepUp.alreadySatisfied) return this.flow.continue(this.returnUrl());
        token = stepUp.pendingToken;
        this.flow.pendingToken = token;
      }
      this.pendingToken.set(token);
      const status = await this.api.post<PendingStatus>(API.session.pending, { pendingToken: token });
      this.status.set(status);
      const choices = [...new Set(status.methods)];
      if (choices.includes('totp') && !choices.includes('recovery')) choices.push('recovery');
      this.choices.set(choices);
      this.method.set(choices.includes('webauthn') ? 'webauthn' : (choices[0] ?? 'totp'));
    } catch (err) {
      this.flow.pendingToken = null;
      if (err instanceof HttpErrorResponse && (err.status === 401 || err.status === 400)) {
        await this.router.navigate(['/login'], {
          queryParams: { tenant: this.tenants.slug(), returnUrl: this.returnUrl(), error: 'mfa_expired' },
        });
      } else {
        this.error.set(problemMessage(err));
      }
    }
  }

  /** Name of the modality of a biometric method ("biometric:{modality}"). */
  protected modalityName(m: string): string {
    return biometricModality(this.modalityOf(m)).label;
  }

  protected modalityOf(m: string): string {
    return m.slice('biometric:'.length);
  }

  protected biometric(m: string, sample: BiometricCaptured): Promise<void> {
    return this.run(() =>
      this.api.post<AssertionResult>(
        API.auth.biometricMfa(this.modalityOf(m)),
        captureForm(sample.images, { pendingToken: this.pendingToken() }, sample.source),
      ),
    );
  }

  /** E-mail or SMS code sent: where it went and the challenge to verify against. */
  protected readonly sent = signal<{ channel: string; challengeId: string; destination: string } | null>(null);
  /** Push approval waiting on the phone: the number to pick there (with number matching). */
  protected readonly push = signal<{ challengeId: string; number: number | null; expiresAt: string } | null>(null);
  private pollTimer: ReturnType<typeof setTimeout> | null = null;

  ngOnDestroy(): void {
    this.stopPolling();
  }

  protected choose(m: string): void {
    this.stopPolling();
    this.method.set(m);
    this.code = '';
    this.sent.set(null);
    this.push.set(null);
    this.error.set(null);
  }

  /** Sends an e-mail or SMS code for the pending sign-in. */
  protected async sendCode(channel: 'email' | 'sms'): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const r = await this.api.post<{ challengeId: string; destination: string }>(API.auth.otpMfaSend, {
        pendingToken: this.pendingToken(),
        channel,
        locale: document.documentElement.lang || null,
      });
      this.code = '';
      this.sent.set({ channel, challengeId: r.challengeId, destination: r.destination });
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected verifyCode(): Promise<void> {
    const s = this.sent();
    if (!s) return Promise.resolve();
    return this.run(() =>
      this.api.post<AssertionResult>(API.auth.otpMfaVerify, {
        pendingToken: this.pendingToken(),
        challengeId: s.challengeId,
        code: this.code.trim(),
      }),
    );
  }

  /** Asks the registered phones for approval, then polls until it is approved, denied or expired. */
  protected async startPush(): Promise<void> {
    this.stopPolling();
    this.busy.set(true);
    this.error.set(null);
    try {
      const r = await this.api.post<{ challengeId: string; number: number | null; expiresAt: string }>(
        API.auth.pushStart,
        {
          pendingToken: this.pendingToken(),
        },
      );
      this.push.set(r);
      this.schedulePoll();
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  private schedulePoll(): void {
    this.pollTimer = setTimeout(() => void this.pollPush(), 2000);
  }

  private async pollPush(): Promise<void> {
    const p = this.push();
    if (!p) return;
    try {
      const r = await this.api.post<{ status: string; assertion: string | null }>(API.auth.pushStatus, {
        pendingToken: this.pendingToken(),
        challengeId: p.challengeId,
      });
      if (r.status === 'approved' && r.assertion) {
        const assertion = r.assertion;
        this.push.set(null);
        await this.run(() => Promise.resolve({ assertion }));
        return;
      }
      if (r.status === 'denied' || r.status === 'expired') {
        this.push.set(null);
        this.error.set(
          r.status === 'denied' ? tk('The request was denied on your phone.') : tk('The request expired. Try again.'),
        );
        return;
      }
      this.schedulePoll();
    } catch (err) {
      this.push.set(null);
      this.error.set(problemMessage(err));
    }
  }

  private stopPolling(): void {
    if (this.pollTimer) clearTimeout(this.pollTimer);
    this.pollTimer = null;
  }

  protected totp(): Promise<void> {
    return this.run(() =>
      this.api.post<AssertionResult>(API.auth.totpVerify, { pendingToken: this.pendingToken(), code: this.code }),
    );
  }

  protected recovery(): Promise<void> {
    return this.run(() =>
      this.api.post<AssertionResult>(API.auth.totpRecovery, { pendingToken: this.pendingToken(), code: this.code }),
    );
  }

  protected securityKey(): Promise<void> {
    return this.run(async () => {
      const { flowId, options } = await this.api.post<CeremonyOptions>(API.auth.passkeyMfaOptions, {
        pendingToken: this.pendingToken(),
      });
      const credential = await getAssertion(options);
      return this.api.post<AssertionResult>(API.auth.passkeyMfaVerify, { flowId, credential });
    });
  }

  protected enrollPasskey(): Promise<void> {
    return this.run(async () => {
      const { flowId, options } = await this.api.post<CeremonyOptions>(API.account.passkeyOptions);
      const credential = await createCredential(options);
      const r = await this.api.post<{ assertion: string | null }>(API.account.passkeys, {
        flowId,
        credential,
        nickname: null,
        pendingToken: this.pendingToken(),
      });
      if (!r.assertion)
        throw new Error(tk('The passkey was added but the sign-in could not be completed. Please sign in again.'));
      return { assertion: r.assertion };
    });
  }

  protected finishEnrolment(e: TotpEnrolled): Promise<void> {
    return this.run(async () => {
      if (!e.assertion)
        throw new Error(
          tk('The authenticator was enabled but the sign-in could not be completed. Please sign in again.'),
        );
      return { assertion: e.assertion };
    });
  }

  private async run(action: () => Promise<AssertionResult>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const { assertion } = await action();
      this.flow.pendingToken = null;
      await this.flow.establish(assertion, this.returnUrl());
    } catch (err) {
      this.error.set(problemMessage(err));
      this.code = '';
    } finally {
      this.busy.set(false);
    }
  }
}
