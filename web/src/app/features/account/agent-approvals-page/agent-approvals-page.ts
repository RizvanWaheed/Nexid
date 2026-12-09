import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { AgentApproval } from '../models/agent-approvals.agent-approval';
import { AgentApprovalUserCode } from '../models/agent-approvals.user-code';

/** Scopes that every sign-in has; not worth asking about. */
const SILENT = new Set(['openid', 'offline_access']);

/**
 * Applications — often AI agents — asking the user's approval to act for them (OpenID Connect CIBA). Reached from the
 * account menu, or from the link in the e-mail or SMS Nexid sends (`?request=` highlights that one). The list refreshes
 * while the page is open. The user can also set a code that applications configured for it must send.
 */
@Component({
  selector: 'nx-agent-approvals-page',
  imports: [FormsModule, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './agent-approvals-page.html',
  styleUrl: './agent-approvals-page.scss',
})
export class AgentApprovalsPage implements OnInit, OnDestroy {
  private readonly api = inject(Api);
  private readonly route = inject(ActivatedRoute);
  protected readonly requests = signal<AgentApproval[]>([]);
  protected readonly userCode = signal<AgentApprovalUserCode | null>(null);
  protected readonly highlighted = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly busy = signal<string | null>(null);
  protected code = '';
  private timer: ReturnType<typeof setInterval> | null = null;

  async ngOnInit(): Promise<void> {
    this.highlighted.set(this.route.snapshot.queryParamMap.get('request'));
    await Promise.all([this.refresh(), this.loadCode()]);
    this.timer = setInterval(() => void this.refresh(), 5000);
  }

  ngOnDestroy(): void {
    if (this.timer) clearInterval(this.timer);
  }

  protected visibleScopes(r: AgentApproval): string[] {
    return r.scopes.filter(s => !SILENT.has(s));
  }

  private async refresh(): Promise<void> {
    try {
      this.requests.set(await this.api.get<AgentApproval[]>(API.account.agentApprovals));
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  private async loadCode(): Promise<void> {
    try {
      this.userCode.set(await this.api.get<AgentApprovalUserCode>(API.account.agentApprovalUserCode));
    } catch {
      this.userCode.set(null);
    }
  }

  protected async decide(r: AgentApproval, approve: boolean): Promise<void> {
    if (!approve || confirm(t('Allow {client} to act for you?', { client: r.clientName }))) {
      this.busy.set(r.id);
      this.message.set(null);
      try {
        await this.api.post(API.account.agentApproval(r.id), { approve });
        this.ok.set(true);
        this.message.set(approve ? t('Approved. {client} can continue.', { client: r.clientName }) : t('Denied.'));
      } catch (err) {
        this.ok.set(false);
        this.message.set(problemMessage(err));
      } finally {
        this.busy.set(null);
        await this.refresh();
      }
    }
  }

  protected async saveCode(): Promise<void> {
    await this.run(async () => {
      this.userCode.set(
        await this.api.put<AgentApprovalUserCode>(API.account.agentApprovalUserCode, { code: this.code }),
      );
      this.code = '';
    }, tk('Code saved. Applications that require it must now send it.'));
  }

  protected async removeCode(): Promise<void> {
    if (!confirm(t('Remove your code? Applications that require one can no longer ask for your approval.'))) return;
    await this.run(async () => {
      await this.api.delete(API.account.agentApprovalUserCode);
      await this.loadCode();
    }, tk('Code removed.'));
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
