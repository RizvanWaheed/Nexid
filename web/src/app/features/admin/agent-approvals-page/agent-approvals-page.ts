import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { TranslatePipe, tk } from '../../../core/i18n';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { CibaPolicy } from '../models/agent-approvals.ciba-policy';

/**
 * Agent approvals (OpenID Connect CIBA): whether applications — typically AI agents — may ask this organisation's
 * users for approval out of band, how users are asked (push, e-mail, SMS, My Account) and for how long a request waits.
 */
@Component({
  selector: 'nx-agent-approvals-admin-page',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './agent-approvals-page.html',
})
export class AgentApprovalsAdminPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly policy = signal<CibaPolicy | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected draft = {
    enabled: false,
    push: true,
    email: true,
    sms: false,
    account: true,
    requireBindingMessage: true,
    defaultExpirySeconds: 300,
  };

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private async load(): Promise<void> {
    try {
      const p = await this.api.get<CibaPolicy>(API.admin.ciba);
      this.policy.set(p);
      this.draft = {
        enabled: p.enabled,
        push: p.push,
        email: p.email,
        sms: p.sms,
        account: p.account,
        requireBindingMessage: p.requireBindingMessage,
        defaultExpirySeconds: p.defaultExpirySeconds,
      };
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected async save(): Promise<void> {
    this.message.set(null);
    try {
      await this.api.put(API.admin.ciba, {
        ...this.draft,
        defaultExpirySeconds: Number(this.draft.defaultExpirySeconds),
      });
      this.ok.set(true);
      this.message.set(tk('Saved.'));
      await this.load();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
