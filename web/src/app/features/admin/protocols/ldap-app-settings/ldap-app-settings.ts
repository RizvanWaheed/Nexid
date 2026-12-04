import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../../core/api';
import { problemMessage } from '../../../../core/problem-message';
import { AuthStore } from '../../../../core/auth.store';
import { AlertBox } from '../../../../shared/ui';
import { LdapAppView } from '../models/ldap-app-view';
import { isNotFound } from '../is-not-found';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../../core/i18n';
import { API } from '../../../../core/api-endpoints';

const ATTRIBUTES = [
  'mail',
  'givenName',
  'sn',
  'displayName',
  'title',
  'departmentNumber',
  'telephoneNumber',
  'preferredLanguage',
  'employeeNumber',
  'memberOf',
  'nexidRole',
];

/** Read-only LDAP virtual directory for a legacy application (LDAP server service). */
@Component({
  selector: 'nx-ldap-app-settings',
  imports: [FormsModule, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './ldap-app-settings.html',
  styleUrl: './ldap-app-settings.scss',
})
export class LdapAppSettings implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  readonly appId = input.required<string>();
  readonly changed = output<void>();
  protected readonly attributes = ATTRIBUTES;
  protected readonly view = signal<LdapAppView | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly secret = signal<{ dn: string; secret: string } | null>(null);
  protected org = '';
  protected released: string[] = [...ATTRIBUTES];
  protected usersCanSearch = false;
  protected accountName = '';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private url(path = ''): string {
    return API.admin.appLdap(this.appId(), path);
  }

  private async load(): Promise<void> {
    try {
      const v = await this.api.get<LdapAppView>(this.url());
      this.view.set(v);
      this.org = v.settings.organization;
      this.released = [...v.settings.releasedAttributes];
      this.usersCanSearch = v.settings.usersCanSearch;
    } catch (err) {
      if (!isNotFound(err)) this.fail(err);
    }
  }

  protected toggle(a: string): void {
    this.released = this.released.includes(a) ? this.released.filter(x => x !== a) : [...this.released, a];
  }

  protected save(): Promise<void> {
    return this.run(
      () =>
        this.api.put(this.url(), {
          organization: this.org,
          releasedAttributes: this.released,
          usersCanSearch: this.usersCanSearch,
        }),
      tk('LDAP settings saved.'),
    );
  }

  protected addAccount(): Promise<void> {
    return this.run(async () => {
      const r = await this.api.post<{ account: { bindDn: string }; secret: string }>(this.url('/service-accounts'), {
        name: this.accountName,
      });
      this.secret.set({ dn: r.account.bindDn, secret: r.secret });
      this.accountName = '';
    }, tk('Service account created. Copy the password now — it is not shown again.'));
  }

  protected rotate(id: string): Promise<void> {
    return this.run(async () => {
      const r = await this.api.post<{ account: { bindDn: string }; secret: string }>(
        this.url(`/service-accounts/${id}/rotate`),
      );
      this.secret.set({ dn: r.account.bindDn, secret: r.secret });
    }, tk('Password rotated.'));
  }

  protected removeAccount(id: string): Promise<void> | void {
    if (!confirm(t('Delete this service account? Applications using it can no longer bind.'))) return;
    return this.run(() => this.api.delete(this.url(`/service-accounts/${id}`)), tk('Service account deleted.'));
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
