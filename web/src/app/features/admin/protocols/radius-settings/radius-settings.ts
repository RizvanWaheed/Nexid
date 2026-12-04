import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../../core/api';
import { problemMessage } from '../../../../core/problem-message';
import { AuthStore } from '../../../../core/auth.store';
import { AlertBox } from '../../../../shared/ui';
import { RadiusClientRow } from '../models/radius-client-row';
import { RadiusMfaMode } from '../models/radius-mfa-mode';
import { RadiusView } from '../models/radius-view';
import { TranslatePipe, t, tk } from '../../../../core/i18n';
import { API } from '../../../../core/api-endpoints';

const BLANK = {
  name: '',
  address: '',
  sharedSecret: '',
  requireMessageAuthenticator: true,
  mfaMode: 'Challenge' as RadiusMfaMode,
  sendRolesAsFilterId: true,
  enabled: true,
};

/** NAS clients (VPN, Wi-Fi, firewalls) of a RADIUS application (RADIUS service). */
@Component({
  selector: 'nx-radius-settings',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './radius-settings.html',
  styleUrl: './radius-settings.scss',
})
export class RadiusSettings implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  readonly appId = input.required<string>();
  readonly changed = output<void>();
  protected readonly view = signal<RadiusView | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly secret = signal<string | null>(null);
  protected readonly editId = signal<string | null>(null);
  protected form = { ...BLANK };

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private url(path = ''): string {
    return API.admin.appRadius(this.appId(), path);
  }

  private async load(): Promise<void> {
    try {
      this.view.set(await this.api.get<RadiusView>(this.url()));
    } catch (err) {
      this.fail(err);
    }
  }

  protected edit(c: RadiusClientRow): void {
    this.editId.set(c.id);
    this.form = { ...c, sharedSecret: '' };
  }

  protected reset(): void {
    this.editId.set(null);
    this.form = { ...BLANK };
  }

  protected save(): Promise<void> {
    const body = { ...this.form, sharedSecret: this.form.sharedSecret || null };
    const id = this.editId();
    return this.run(async () => {
      const r = id
        ? await this.api.put<{ sharedSecret: string | null }>(this.url(`/clients/${id}`), body)
        : await this.api.post<{ sharedSecret: string | null }>(this.url('/clients'), body);
      this.secret.set(r.sharedSecret);
      this.reset();
    }, tk('NAS client saved.'));
  }

  protected rotate(id: string): Promise<void> | void {
    if (!confirm(t('Generate a new shared secret? The NAS must be updated at the same time.'))) return;
    return this.run(
      async () =>
        this.secret.set(
          (await this.api.post<{ sharedSecret: string }>(this.url(`/clients/${id}/rotate-secret`))).sharedSecret,
        ),
      tk('Secret rotated. Copy it now — it will not be shown again.'),
    );
  }

  protected remove(id: string): Promise<void> | void {
    if (!confirm(t('Delete this NAS client?'))) return;
    return this.run(() => this.api.delete(this.url(`/clients/${id}`)), tk('NAS client deleted.'));
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.load();
      this.changed.emit();
    } catch (err) {
      this.fail(err);
    }
  }

  private fail(err: unknown): void {
    this.ok.set(false);
    this.message.set(problemMessage(err));
  }
}
