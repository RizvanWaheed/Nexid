import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AlertBox } from '../../../shared/ui';
import { KerberosRealm } from '../models/kerberos.realm';
import { KerberosUserMapping } from '../models/kerberos.user-mapping';
import { TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

const BLANK = { realm: '', userMapping: 'PrincipalAsEmail' as KerberosUserMapping, emailDomain: '', enabled: true };

/** Integrated Windows Authentication: Kerberos realms whose users sign in without a password on domain-joined devices. */
@Component({
  selector: 'nx-kerberos',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './kerberos-page.html',
  styleUrl: './kerberos-page.scss',
})
export class KerberosPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly origin = location.origin;
  protected readonly host = location.hostname;
  protected readonly realms = signal<KerberosRealm[]>([]);
  protected readonly editId = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form = { ...BLANK };

  async ngOnInit(): Promise<void> {
    this.realms.set(await this.api.get<KerberosRealm[]>(API.admin.kerberosRealms));
  }

  protected label(r: KerberosRealm): string {
    return r.userMapping === 'NameAsUserName'
      ? tk('name = user name')
      : r.userMapping === 'NameWithEmailDomain'
        ? `name@${r.emailDomain}`
        : 'principal = e-mail';
  }

  protected edit(r: KerberosRealm): void {
    this.editId.set(r.id);
    this.form = { realm: r.realm, userMapping: r.userMapping, emailDomain: r.emailDomain ?? '', enabled: r.enabled };
  }

  protected reset(): void {
    this.editId.set(null);
    this.form = { ...BLANK };
  }

  protected async save(): Promise<void> {
    const id = this.editId();
    const body = { ...this.form, emailDomain: this.form.emailDomain || null };
    await this.run(async () => {
      if (id) await this.api.put(API.admin.kerberosRealm(id), body);
      else await this.api.post(API.admin.kerberosRealms, body);
      this.reset();
    }, tk('Realm saved.'));
  }

  protected async remove(id: string): Promise<void> {
    if (!confirm(t('Delete this realm?'))) return;
    await this.run(() => this.api.delete(API.admin.kerberosRealm(id)), tk('Realm deleted.'));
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
