import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AccessRequestStatus } from '../../../core/models';
import { AgoPipe, AlertBox, StatusBadge } from '../../../shared/ui';
import { RequestRow } from '../models/governance.request-row';
import { TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-access-requests',
  imports: [FormsModule, AgoPipe, AlertBox, StatusBadge, TranslatePipe],
  templateUrl: './access-requests-page.html',
  styleUrl: './access-requests-page.scss',
})
export class AccessRequestsPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly rows = signal<RequestRow[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected status: AccessRequestStatus | null = 'Pending';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  protected async load(): Promise<void> {
    this.rows.set(await this.api.get<RequestRow[]>(API.admin.accessRequests, { status: this.status }));
  }

  protected async decide(r: RequestRow, approve: boolean): Promise<void> {
    const comment = prompt(approve ? t('Comment (optional)') : t('Reason for rejection'));
    if (!approve && comment === null) return;
    try {
      await this.api.post(API.admin.accessRequestDecision(r.id), { approve, comment });
      this.ok.set(true);
      this.message.set(approve ? tk('Approved and provisioned.') : 'Rejected.');
      await this.load();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
