import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AgoPipe, AlertBox } from '../../../shared/ui';
import { AdminSession } from '../models/sessions.admin-session';
import { NxDatePipe, TranslatePipe, t } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/** Real-time view of active sessions per user and device with single or bulk revocation. */
@Component({
  selector: 'nx-admin-sessions',
  imports: [FormsModule, RouterLink, AgoPipe, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './sessions-page.html',
  styleUrl: './sessions-page.scss',
})
export class AdminSessionsPage implements OnInit, OnDestroy {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly sessions = signal<AdminSession[]>([]);
  protected readonly selected = signal(new Set<string>());
  protected readonly filter = signal('');
  protected readonly noMfaOnly = signal(false);
  protected readonly message = signal<string | null>(null);
  private timer?: ReturnType<typeof setInterval>;

  protected readonly filtered = computed(() => {
    const f = this.filter().toLowerCase();
    return this.sessions().filter(
      s =>
        (!this.noMfaOnly() || !s.mfa) &&
        (!f || [s.user, s.email, s.ipAddress, s.deviceLabel].some(v => v?.toLowerCase().includes(f))),
    );
  });

  async ngOnInit(): Promise<void> {
    await this.refresh();
    this.timer = setInterval(() => void this.refresh(), 15_000);
  }

  ngOnDestroy(): void {
    clearInterval(this.timer);
  }

  private async refresh(): Promise<void> {
    this.sessions.set(await this.api.get<AdminSession[]>(API.admin.sessions));
  }

  protected toggle(id: string): void {
    const next = new Set(this.selected());
    if (next.has(id)) next.delete(id);
    else next.add(id);
    this.selected.set(next);
  }

  protected toggleAll(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.selected.set(
      new Set(
        checked
          ? this.filtered()
              .filter(s => !s.current)
              .map(s => s.id)
          : [],
      ),
    );
  }

  protected async revoke(id: string): Promise<void> {
    try {
      await this.api.delete(API.admin.session(id));
      await this.refresh();
    } catch (err) {
      this.message.set(problemMessage(err));
    }
  }

  protected async revokeSelected(): Promise<void> {
    if (!confirm(t('Revoke {size} session(s)?', { size: this.selected().size }))) return;
    const r = await this.api.post<{ revoked: number }>(API.admin.revokeSessions, {
      sessionIds: [...this.selected()],
      userId: null,
      allUsers: false,
      reason: null,
    });
    this.message.set(`${r.revoked} session(s) revoked.`);
    this.selected.set(new Set());
    await this.refresh();
  }

  protected async revokeAll(): Promise<void> {
    const reason = prompt(t('Sign out every user in this organisation (except you)? Enter a reason to confirm.'));
    if (!reason) return;
    const r = await this.api.post<{ revoked: number }>(API.admin.revokeSessions, {
      sessionIds: null,
      userId: null,
      allUsers: true,
      reason,
    });
    this.message.set(`${r.revoked} session(s) revoked.`);
    await this.refresh();
  }
}
