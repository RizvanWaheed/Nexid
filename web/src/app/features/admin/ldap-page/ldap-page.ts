import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AgoPipe, AlertBox } from '../../../shared/ui';
import { AttributeMap } from '../models/ldap.attribute-map';
import { Connector } from '../models/ldap.connector';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

const AD_MAP: AttributeMap = {
  uniqueId: 'objectGUID',
  username: 'sAMAccountName',
  email: 'mail',
  displayName: 'displayName',
  givenName: 'givenName',
  familyName: 'sn',
  department: 'department',
  jobTitle: 'title',
  memberOf: 'memberOf',
};

const OPENLDAP_MAP: AttributeMap = {
  uniqueId: 'entryUUID',
  username: 'uid',
  email: 'mail',
  displayName: 'cn',
  givenName: 'givenName',
  familyName: 'sn',
  department: 'departmentNumber',
  jobTitle: 'title',
  memberOf: 'memberOf',
};

function blank() {
  return {
    name: '',
    host: '',
    port: 636,
    useSsl: true,
    isActiveDirectory: true,
    bindDn: '',
    bindPassword: '',
    baseDn: '',
    userFilter: '(&(objectClass=user)(objectCategory=person))',
    loginAttribute: 'sAMAccountName',
    attributeMap: { ...AD_MAP },
    jitProvisioning: true,
    syncGroups: true,
    deprovisionMissing: false,
    syncIntervalMinutes: 60,
    enabled: true,
  };
}

@Component({
  selector: 'nx-ldap',
  imports: [FormsModule, AgoPipe, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './ldap-page.html',
  styleUrl: './ldap-page.scss',
})
export class LdapPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly connectors = signal<Connector[]>([]);
  protected readonly editing = signal(false);
  protected readonly editId = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly mapKeys = Object.keys(AD_MAP) as (keyof AttributeMap)[];
  protected form = blank();

  async ngOnInit(): Promise<void> {
    this.connectors.set(await this.api.get<Connector[]>(API.admin.ldapConnections));
  }

  protected preset(ad: boolean): void {
    this.form.attributeMap = ad ? { ...AD_MAP } : { ...OPENLDAP_MAP };
    this.form.userFilter = ad ? '(&(objectClass=user)(objectCategory=person))' : '(objectClass=inetOrgPerson)';
    this.form.loginAttribute = ad ? 'sAMAccountName' : 'uid';
  }

  protected startNew(): void {
    this.form = blank();
    this.editId.set(null);
    this.editing.set(true);
  }

  protected edit(c: Connector): void {
    this.form = { ...blank(), ...c, bindPassword: '', attributeMap: { ...c.attributeMap } };
    this.editId.set(c.id);
    this.editing.set(true);
  }

  private async run(action: () => Promise<string>): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    try {
      this.message.set(await action());
      this.ok.set(true);
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected save(): Promise<void> {
    return this.run(async () => {
      const body = { ...this.form, bindPassword: this.form.bindPassword || null };
      const id = this.editId();
      if (id) await this.api.put(API.admin.ldapConnection(id), body);
      else await this.api.post(API.admin.ldapConnections, body);
      this.editing.set(false);
      return tk('Connector saved.');
    });
  }

  protected test(c: Connector): Promise<void> {
    return this.run(async () => {
      const r = await this.api.post<{ ok: boolean; message: string }>(API.admin.ldapConnectionTest(c.id));
      if (!r.ok) throw new Error(r.message);
      return r.message;
    });
  }

  protected sync(c: Connector): Promise<void> {
    return this.run(async () => {
      const r = await this.api.post<{
        seen: number;
        created: number;
        updated: number;
        disabled: number;
        deprovisioned: number;
        skipped: number;
        warnings: string[];
      }>(API.admin.ldapConnectionSync(c.id));
      return (
        t(
          'Sync complete: {seen} seen, {created} created, {updated} updated, {disabled} disabled, {deprovisioned} deprovisioned, {skipped} skipped.',
          {
            seen: r.seen,
            created: r.created,
            updated: r.updated,
            disabled: r.disabled,
            deprovisioned: r.deprovisioned,
            skipped: r.skipped,
          },
        ) + (r.warnings.length ? ` ${r.warnings.slice(0, 3).join(' ')}` : '')
      );
    });
  }

  protected remove(c: Connector): Promise<void> | void {
    if (!confirm(t('Delete connector {name}?', { name: c.name }))) return;
    return this.run(async () => {
      await this.api.delete(API.admin.ldapConnection(c.id));
      return tk('Connector deleted.');
    });
  }
}
