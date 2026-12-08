import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { captureForm } from '../../../core/capture-form';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { biometricModality } from '../../../core/models';
import { problemCode } from '../../../core/problem-code';
import { problemMessage } from '../../../core/problem-message';
import { BiometricCapture } from '../../../shared/biometric-capture/biometric-capture';
import { BiometricCaptured } from '../../../shared/biometric-captured';
import { AgoPipe, AlertBox } from '../../../shared/ui';
import { AccountBiometrics } from '../models/biometrics.account-biometrics';

/**
 * Self-service biometrics (biometric service): enroll a face, fingerprint, iris… for sign-in and MFA, add samples,
 * remove one. Removing, or adding one when another is already enrolled, needs a second factor in this session.
 */
@Component({
  selector: 'nx-biometrics-card',
  imports: [AlertBox, AgoPipe, BiometricCapture, TranslatePipe, NxDatePipe],
  templateUrl: './biometrics-card.html',
  styleUrl: './biometrics-card.scss',
})
export class BiometricsCard implements OnInit {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly view = signal<AccountBiometrics | null>(null);
  protected readonly enrolling = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly stepUp = signal(false);
  protected readonly label = (slug: string): string => biometricModality(slug).label;

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    try {
      this.view.set(await this.api.get<AccountBiometrics>(API.account.biometrics));
    } catch (err) {
      // Not deployed or not offered: the card stays hidden.
      if (!(err instanceof HttpErrorResponse && (err.status === 404 || err.status === 503))) this.fail(err);
    }
  }

  protected async enroll(modality: string, sample: BiometricCaptured): Promise<void> {
    await this.act(
      () => this.api.post(API.account.biometric(modality), captureForm(sample.images, {}, sample.source)),
      tk('Biometric saved. It can be used to sign in in a moment.'),
    );
    this.enrolling.set(null);
  }

  protected remove(modality: string): Promise<void> | void {
    if (!confirm(t('Remove this biometric? Its samples are deleted.'))) return;
    return this.act(() => this.api.delete(API.account.biometric(modality)), tk('Biometric removed.'));
  }

  /** Step-up: verify a second factor (MFA page), then come back here. */
  protected verify(): Promise<boolean> {
    return this.router.navigate(['/login/mfa'], { queryParams: { returnUrl: '/account/security' } });
  }

  private async act(action: () => Promise<unknown>, success: string): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    this.stepUp.set(false);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      // The factor is projected from the modality's event: give the bus a moment before re-reading.
      await new Promise(r => setTimeout(r, 1200));
      await this.refresh();
    } catch (err) {
      this.fail(err);
    } finally {
      this.busy.set(false);
    }
  }

  private fail(err: unknown): void {
    this.ok.set(false);
    this.stepUp.set(problemCode(err) === 'step_up_required');
    this.message.set(problemMessage(err));
  }
}
