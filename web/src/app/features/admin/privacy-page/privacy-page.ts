import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { download } from '../../../core/download';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { DsarStatus, DsarType } from '../../../core/models';
import { AlertBox, StatusBadge } from '../../../shared/ui';
import { DsarRow } from '../models/privacy.dsar-row';
import { DsarDetail } from '../models/privacy.dsar-detail';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { ConsentPurposes } from '../consent-purposes/consent-purposes';

/** DSAR panel — LGPD data-subject requests with the 15-day statutory deadline. */
@Component({
  selector: 'nx-dsar',
  imports: [FormsModule, RouterLink, AlertBox, StatusBadge, TranslatePipe, NxDatePipe, ConsentPurposes],
  templateUrl: './privacy-page.html',
  styleUrl: './privacy-page.scss',
})
export class DsarPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly rows = signal<DsarRow[]>([]);
  protected readonly detail = signal<DsarDetail | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected status: DsarStatus | null = null;
  protected reg = { subjectEmail: '', type: 'Access' as DsarType, details: '' };

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  protected async load(): Promise<void> {
    this.rows.set(await this.api.get<DsarRow[]>(API.admin.privacyRequests, { status: this.status }));
  }

  protected async open(id: string): Promise<void> {
    this.detail.set(await this.api.get<DsarDetail>(API.admin.privacyRequest(id)));
  }

  private async run(id: string, action: () => Promise<unknown>, success: string): Promise<void> {
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.load();
      await this.open(id);
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected async register(): Promise<void> {
    try {
      const r = await this.api.post<{ id: string; linked: boolean }>(API.admin.privacyRequests, {
        ...this.reg,
        details: this.reg.details || null,
      });
      this.message.set(
        r.linked
          ? tk('Request registered and linked to the identity.')
          : tk('Request registered. No identity matched that e-mail.'),
      );
      this.ok.set(true);
      this.reg = { subjectEmail: '', type: 'Access', details: '' };
      await this.load();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected act(d: DsarDetail, path: 'start' | 'fulfil-access'): Promise<void> {
    return this.run(
      d.id,
      () => this.api.post(API.admin.privacyRequestAction(d.id, path)),
      path === 'start' ? tk('Processing started.') : tk('Export generated and request completed.'),
    );
  }

  protected erase(d: DsarDetail): Promise<void> | void {
    if (
      !confirm(
        t(
          'Permanently erase this person’s personal data? Sessions, credentials and entitlements are removed; the audit trail is retained pseudonymised.',
        ),
      )
    )
      return;
    return this.run(
      d.id,
      () => this.api.post(API.admin.privacyRequestAction(d.id, 'erase')),
      tk(
        'Erasure dispatched to every service. The request closes automatically once the Directory confirms (refresh in a few seconds).',
      ),
    );
  }

  protected complete(d: DsarDetail): Promise<void> | void {
    const notes = prompt(t('Describe how the request was fulfilled'));
    if (!notes) return;
    return this.run(
      d.id,
      () => this.api.post(API.admin.privacyRequestAction(d.id, 'complete'), { notes }),
      tk('Request completed.'),
    );
  }

  protected reject(d: DsarDetail): Promise<void> | void {
    const notes = prompt(t('Legal basis for refusing the request (LGPD art. 18 §4)'));
    if (!notes) return;
    return this.run(
      d.id,
      () => this.api.post(API.admin.privacyRequestAction(d.id, 'reject'), { notes }),
      tk('Request rejected.'),
    );
  }

  protected downloadExport(id: string): void {
    download(API.admin.privacyRequestAction(id, 'export'));
  }
}
