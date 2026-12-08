import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, signal } from '@angular/core';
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
export class MfaPage implements OnInit {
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

  protected choose(m: string): void {
    this.method.set(m);
    this.code = '';
    this.error.set(null);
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
