import { Component, inject, OnInit, signal } from '@angular/core';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AgoPipe, AlertBox } from '../../../shared/ui';
import { MySession } from '../models/sessions.my-session';
import { NxDatePipe, TranslatePipe, t } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-my-sessions',
  imports: [AgoPipe, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './sessions-page.html',
  styleUrl: './sessions-page.scss',
})
export class MySessionsPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly sessions = signal<MySession[]>([]);
  protected readonly busy = signal(false);
  protected readonly message = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    this.sessions.set(await this.api.get<MySession[]>(API.account.sessions));
  }

  protected async revoke(id: string): Promise<void> {
    try {
      await this.api.delete(API.account.session(id));
      await this.refresh();
    } catch (err) {
      this.message.set(problemMessage(err));
    }
  }

  protected async revokeOthers(): Promise<void> {
    if (!confirm(t('Sign out every other device?'))) return;
    this.busy.set(true);
    try {
      const r = await this.api.post<{ revoked: number }>(API.account.revokeOtherSessions);
      this.message.set(t('{revoked} session(s) signed out.', { revoked: r.revoked }));
      await this.refresh();
    } finally {
      this.busy.set(false);
    }
  }
}
