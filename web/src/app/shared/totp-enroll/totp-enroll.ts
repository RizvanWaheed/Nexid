import QRCode from 'qrcode';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../core/api';
import { problemMessage } from '../../core/problem-message';
import { AlertBox } from '../ui';
import { TotpEnrolled } from '../totp-enrolled';
import { TranslatePipe } from '../../core/i18n';
import { API } from '../../core/api-endpoints';

/** Authenticator-app enrolment (TOTP service): QR code + manual key, confirmed by a first code. */
@Component({
  selector: 'nx-totp-enroll',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './totp-enroll.html',
  styleUrl: './totp-enroll.scss',
})
export class TotpEnroll implements OnInit {
  private readonly api = inject(Api);
  /** Pending sign-in token while enrolling as part of an MFA challenge. */
  readonly pendingToken = input<string | null>(null);
  readonly enrolled = output<TotpEnrolled>();

  protected readonly qr = signal<string | null>(null);
  protected readonly sharedKey = signal('');
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected code = '';

  async ngOnInit(): Promise<void> {
    try {
      const setup = await this.api.post<{ sharedKey: string; otpauthUri: string }>(API.account.totpSetup);
      this.sharedKey.set(setup.sharedKey);
      this.qr.set(await QRCode.toDataURL(setup.otpauthUri, { margin: 1, width: 336, errorCorrectionLevel: 'M' }));
    } catch (err) {
      this.error.set(problemMessage(err));
    }
  }

  protected async confirm(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const result = await this.api.post<TotpEnrolled>(API.account.totpEnable, {
        code: this.code,
        pendingToken: this.pendingToken(),
      });
      this.enrolled.emit(result);
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
