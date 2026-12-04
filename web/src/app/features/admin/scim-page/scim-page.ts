import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AlertBox } from '../../../shared/ui';
import { ScimClientRow } from '../models/scim.client';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/** Inbound SCIM 2.0 provisioning: HR systems and upstream IdPs create, update and deprovision users and groups. */
@Component({
  selector: 'nx-scim',
  imports: [FormsModule, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './scim-page.html',
  styleUrl: './scim-page.scss',
})
export class ScimPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly clients = signal<ScimClientRow[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly token = signal<string | null>(null);
  protected readonly baseUrl = computed(
    () => this.clients()[0]?.baseUrl ?? `${location.origin}/scim/v2/${this.store.me()?.tenant.slug ?? '{tenant}'}`,
  );
  protected name = '';
  protected days: number | null = null;

  async ngOnInit(): Promise<void> {
    this.clients.set(await this.api.get<ScimClientRow[]>(API.admin.scimClients));
  }

  protected async create(): Promise<void> {
    await this.run(async () => {
      const r = await this.api.post<{ token: string }>(API.admin.scimClients, {
        name: this.name,
        expiresInDays: this.days || null,
      });
      this.token.set(r.token);
      this.name = '';
      this.days = null;
    }, tk('Client created. Copy the token now — it is not shown again.'));
  }

  protected async toggle(c: ScimClientRow): Promise<void> {
    await this.run(
      () => this.api.post(API.admin.scimClientAction(c.id, c.enabled ? 'disable' : 'enable')),
      c.enabled ? tk('Client disabled.') : tk('Client enabled.'),
    );
  }

  protected async remove(id: string): Promise<void> {
    if (!confirm(t('Delete this client? Its token stops working immediately.'))) return;
    await this.run(() => this.api.delete(API.admin.scimClient(id)), tk('Client deleted.'));
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
