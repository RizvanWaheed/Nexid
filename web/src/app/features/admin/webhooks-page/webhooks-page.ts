import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AgoPipe, AlertBox, StatusBadge } from '../../../shared/ui';
import { Hook } from '../models/webhooks.hook';
import { Delivery } from '../models/webhooks.delivery';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { environment } from '../../../../environments/environment';

/** SIEM integration: signed HTTPS webhooks (JSON or CEF) with retries — Splunk HEC, Sentinel, Elastic, QRadar, etc. */
@Component({
  selector: 'nx-webhooks',
  imports: [FormsModule, AgoPipe, AlertBox, StatusBadge, TranslatePipe, NxDatePipe],
  templateUrl: './webhooks-page.html',
  styleUrl: './webhooks-page.scss',
})
export class WebhooksPage implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly hooks = signal<Hook[]>([]);
  protected readonly deliveries = signal<Delivery[]>([]);
  protected readonly openId = signal<string | null>(null);
  protected readonly editing = signal(false);
  protected readonly editId = signal<string | null>(null);
  protected readonly secret = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form = { name: '', url: '', format: 'Json' as 'Json' | 'Cef', enabled: true };
  protected prefixes = '';

  async ngOnInit(): Promise<void> {
    this.hooks.set(await this.api.get<Hook[]>(API.admin.webhooks));
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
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

  protected startNew(): void {
    this.form = { name: '', url: '', format: 'Json', enabled: true };
    this.prefixes = '';
    this.editId.set(null);
    this.editing.set(true);
  }

  protected edit(h: Hook): void {
    this.form = { name: h.name, url: h.url, format: h.format, enabled: h.enabled };
    this.prefixes = h.eventPrefixes.join(', ');
    this.editId.set(h.id);
    this.editing.set(true);
  }

  protected save(): Promise<void> {
    const body = {
      ...this.form,
      eventPrefixes: this.prefixes
        .split(',')
        .map(p => p.trim())
        .filter(Boolean),
    };
    return this.run(async () => {
      const id = this.editId();
      if (id) await this.api.put(API.admin.webhook(id), body);
      else this.secret.set((await this.api.post<{ signingSecret: string }>(API.admin.webhooks, body)).signingSecret);
      this.editing.set(false);
    }, tk('Destination saved.'));
  }

  protected test(h: Hook): Promise<void> {
    return this.run(
      () => this.api.post(API.admin.webhookTest(h.id)),
      tk('Test event queued; it will be delivered within a few seconds.'),
    );
  }

  protected rotate(h: Hook): Promise<void> | void {
    if (!confirm(t('Rotate the signing secret? Update your SIEM collector immediately.'))) return;
    return this.run(
      async () =>
        this.secret.set(
          (await this.api.post<{ signingSecret: string }>(API.admin.webhookRotateSecret(h.id))).signingSecret,
        ),
      tk('Secret rotated.'),
    );
  }

  protected remove(h: Hook): Promise<void> | void {
    if (!confirm(`Delete ${h.name}?`)) return;
    return this.run(() => this.api.delete(API.admin.webhook(h.id)), tk('Destination deleted.'));
  }

  protected async showDeliveries(h: Hook): Promise<void> {
    if (this.openId() === h.id) {
      this.openId.set(null);
      return;
    }
    this.deliveries.set(await this.api.get<Delivery[]>(API.admin.webhookDeliveries(h.id)));
    this.openId.set(h.id);
  }

  protected async retry(h: Hook, deliveryId: string): Promise<void> {
    await this.api.post(API.admin.webhookDeliveryRetry(deliveryId));
    this.deliveries.set(await this.api.get<Delivery[]>(API.admin.webhookDeliveries(h.id)));
  }
}
