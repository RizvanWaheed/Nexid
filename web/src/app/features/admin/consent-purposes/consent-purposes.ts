import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { ConsentLegalBasis, ConsentPurpose } from '../../../core/models';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';

interface PurposeSummary {
  key: string;
  name: string;
  version: number;
  granted: number;
  withdrawn: number;
}

const EMPTY = {
  key: '',
  name: '',
  description: '',
  legalBasis: 'Consent' as ConsentLegalBasis,
  askAtSignIn: true,
  requireNewConsent: false,
};

/**
 * Processing purposes (GDPR art. 6/7): what the organisation uses personal data for and on which legal basis. Consent
 * purposes are asked after sign-in and recorded per user and version; a material change asks everyone again.
 */
@Component({
  selector: 'nx-consent-purposes',
  imports: [FormsModule, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './consent-purposes.html',
})
export class ConsentPurposes implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly purposes = signal<ConsentPurpose[]>([]);
  protected readonly summary = signal<Record<string, PurposeSummary>>({});
  protected readonly editing = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly bases: { value: ConsentLegalBasis; label: string }[] = [
    { value: 'Consent', label: tk('Consent') },
    { value: 'Contract', label: tk('Contract') },
    { value: 'LegalObligation', label: tk('Legal obligation') },
    { value: 'VitalInterests', label: tk('Vital interests') },
    { value: 'PublicTask', label: tk('Public task') },
    { value: 'LegitimateInterests', label: tk('Legitimate interests') },
  ];
  protected draft = { ...EMPTY };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    try {
      const [list, summary] = await Promise.all([
        this.api.get<ConsentPurpose[]>(API.admin.privacyPurposes),
        this.api.get<PurposeSummary[]>(API.admin.consentSummary),
      ]);
      this.purposes.set(list);
      this.summary.set(Object.fromEntries(summary.map(s => [s.key, s])));
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected basisLabel(b: ConsentLegalBasis): string {
    return this.bases.find(x => x.value === b)?.label ?? b;
  }

  protected edit(p: ConsentPurpose | null): void {
    this.editing.set(p?.id ?? 'new');
    this.draft = p
      ? {
          key: p.key,
          name: p.name,
          description: p.description,
          legalBasis: p.legalBasis,
          askAtSignIn: p.askAtSignIn,
          requireNewConsent: false,
        }
      : { ...EMPTY };
  }

  protected async save(): Promise<void> {
    const id = this.editing();
    await this.run(async () => {
      if (id === 'new') await this.api.post(API.admin.privacyPurposes, this.draft);
      else if (id) await this.api.put(API.admin.privacyPurpose(id), this.draft);
      this.editing.set(null);
    }, tk('Saved.'));
  }

  protected retire(p: ConsentPurpose): Promise<void> {
    if (!confirm(t('Retire "{name}"? Existing records are kept.', { name: p.name }))) return Promise.resolve();
    return this.run(() => this.api.delete(API.admin.privacyPurpose(p.id)), tk('Retired.'));
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.refresh();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
