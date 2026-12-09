import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { download } from '../../../core/download';
import { problemMessage } from '../../../core/problem-message';
import { DsarType } from '../../../core/models';
import { AlertBox, StatusBadge } from '../../../shared/ui';
import { PrivacyRequest } from '../models/privacy.privacy-request';
import { MyConsent } from '../models/consents.my-consent';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/** Data-subject rights under LGPD art. 18 (and GDPR art. 15–20). */
@Component({
  selector: 'nx-privacy',
  imports: [FormsModule, AlertBox, StatusBadge, TranslatePipe, NxDatePipe],
  templateUrl: './privacy-page.html',
  styleUrl: './privacy-page.scss',
})
export class PrivacyPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly requests = signal<PrivacyRequest[]>([]);
  /** Per-purpose consent (null: no purposes, or the privacy module is not deployed). */
  protected readonly consents = signal<MyConsent[] | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected type: DsarType = 'Access';
  protected details = '';

  private async loadConsents(): Promise<void> {
    try {
      const list = await this.api.get<MyConsent[]>(API.account.consents);
      this.consents.set(list.length ? list : null);
    } catch {
      this.consents.set(null);
    }
  }

  /** Grants or withdraws consent for one purpose (withdrawing is as easy as granting). */
  protected async setConsent(c: MyConsent, granted: boolean): Promise<void> {
    this.message.set(null);
    try {
      await this.api.put(API.account.consents, { choices: [{ key: c.purpose.key, granted }], source: 'account' });
      this.ok.set(true);
      this.message.set(granted ? tk('Consent given.') : tk('Consent withdrawn.'));
      await this.loadConsents();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  async ngOnInit(): Promise<void> {
    void this.loadConsents();
    this.requests.set(await this.api.get<PrivacyRequest[]>(API.account.privacyRequests));
  }

  protected exportNow(): void {
    download(API.account.privacyExport);
  }

  protected async submit(): Promise<void> {
    if (this.type === 'Erasure' && !confirm(t('Request permanent deletion of your personal data?'))) return;
    try {
      await this.api.post(API.account.privacyRequests, { type: this.type, details: this.details || null });
      this.ok.set(true);
      this.message.set(tk('Request received. We will respond within 15 days.'));
      this.details = '';
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
