import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import QRCode from 'qrcode';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { NxDatePipe, TranslatePipe, tk } from '../../../core/i18n';
import { problemMessage } from '../../../core/problem-message';
import { AgoPipe, AlertBox } from '../../../shared/ui';
import { OtpStatus } from '../models/otp.otp-status';

/**
 * E-mail codes, SMS codes and push approval as second factors (otp service). Only the methods the organisation turned
 * on are shown. A phone number is confirmed with a code before it is used; a phone app is registered by scanning a QR code.
 */
@Component({
  selector: 'nx-otp-card',
  imports: [FormsModule, AlertBox, AgoPipe, TranslatePipe, NxDatePipe],
  templateUrl: './otp-card.html',
})
export class OtpCard implements OnInit {
  private readonly api = inject(Api);
  protected readonly status = signal<OtpStatus | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly smsChallenge = signal<{ challengeId: string; phone: string } | null>(null);
  protected readonly activation = signal<{ code: string; expiresAt: string; uri: string; qr: string } | null>(null);
  protected phone = '';
  protected smsCode = '';

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  protected async refresh(): Promise<void> {
    try {
      this.status.set(await this.api.get<OtpStatus>(API.account.otp));
    } catch {
      this.status.set(null);
    }
  }

  protected toggleEmail(enable: boolean): Promise<void> {
    return this.run(
      () => (enable ? this.api.post(API.account.otpEmail) : this.api.delete(API.account.otpEmail)),
      enable ? tk('E-mail codes are on.') : tk('E-mail codes are off.'),
    );
  }

  protected startSms(): Promise<void> {
    return this.run(async () => {
      const r = await this.api.post<{ challengeId: string; phone: string }>(API.account.otpSms, {
        phone: this.phone,
        locale: document.documentElement.lang || null,
      });
      this.smsCode = '';
      this.smsChallenge.set(r);
    }, null);
  }

  protected confirmSms(): Promise<void> {
    const c = this.smsChallenge();
    if (!c) return Promise.resolve();
    return this.run(async () => {
      await this.api.post(API.account.otpSmsConfirm, { challengeId: c.challengeId, code: this.smsCode.trim() });
      this.smsChallenge.set(null);
      this.phone = '';
    }, tk('Your phone number is confirmed.'));
  }

  protected removeSms(): Promise<void> {
    return this.run(() => this.api.delete(API.account.otpSms), tk('The phone number was removed.'));
  }

  protected addDevice(): Promise<void> {
    return this.run(async () => {
      const r = await this.api.post<{ code: string; expiresAt: string; uri: string }>(API.account.otpPushActivations);
      const qr = await QRCode.toDataURL(r.uri, { margin: 1, width: 280, errorCorrectionLevel: 'M' });
      this.activation.set({ ...r, qr });
    }, null);
  }

  protected removeDevice(id: string): Promise<void> {
    return this.run(() => this.api.delete(API.account.otpPushDevice(id)), tk('The phone was removed.'));
  }

  private async run(action: () => Promise<unknown>, success: string | null): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.refresh();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
