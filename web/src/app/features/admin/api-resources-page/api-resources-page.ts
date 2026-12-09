import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { TranslatePipe, t, tk } from '../../../core/i18n';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { ApiResource } from '../models/api-resources.api-resource';

const EMPTY = {
  identifier: '',
  name: '',
  description: '',
  scopes: '',
  enabled: true,
  documentationUrl: '',
  policyUrl: '',
  termsUrl: '',
  dynamicClients: false,
};

/**
 * API resources (RFC 8707): the APIs — MCP servers, company APIs — that applications can ask access tokens for with
 * `resource=`. Each token is bound to one of them (its only audience) and carries only the scopes it accepts.
 */
@Component({
  selector: 'nx-api-resources-page',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './api-resources-page.html',
})
export class ApiResourcesPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly resources = signal<ApiResource[]>([]);
  protected readonly editing = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected draft = { ...EMPTY };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    try {
      this.resources.set(await this.api.get<ApiResource[]>(API.admin.apiResources));
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected edit(r: ApiResource | null): void {
    this.editing.set(r?.id ?? 'new');
    this.draft = r
      ? {
          identifier: r.identifier,
          name: r.name,
          description: r.description ?? '',
          scopes: r.scopes.join(' '),
          enabled: r.enabled,
          documentationUrl: r.documentationUrl ?? '',
          policyUrl: r.policyUrl ?? '',
          termsUrl: r.termsUrl ?? '',
          dynamicClients: !!r.dynamicClients,
        }
      : { ...EMPTY };
  }

  protected save(): Promise<void> {
    const id = this.editing();
    const body = {
      identifier: this.draft.identifier.trim(),
      name: this.draft.name.trim(),
      description: this.draft.description.trim() || null,
      scopes: this.draft.scopes.split(/[\s,]+/).filter(Boolean),
      enabled: this.draft.enabled,
      documentationUrl: this.draft.documentationUrl.trim() || null,
      policyUrl: this.draft.policyUrl.trim() || null,
      termsUrl: this.draft.termsUrl.trim() || null,
      dynamicClients: this.draft.dynamicClients,
    };
    return this.run(async () => {
      if (id === 'new') await this.api.post(API.admin.apiResources, body);
      else if (id) await this.api.put(API.admin.apiResource(id), body);
      this.editing.set(null);
    }, tk('Saved.'));
  }

  protected remove(r: ApiResource): Promise<void> {
    if (!r.id) return Promise.resolve();
    const warning =
      r.applications > 0
        ? t('Delete {name}? {count} applications lose access to it.', { name: r.name, count: r.applications })
        : t('Delete {name}?', { name: r.name });
    if (!confirm(warning)) return Promise.resolve();
    return this.run(() => this.api.delete(API.admin.apiResource(r.id!)), tk('Deleted.'));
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
