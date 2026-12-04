import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { download } from '../../../core/download';
import { problemMessage } from '../../../core/problem-message';
import { Paged } from '../../../core/models';
import { AlertBox, StatusBadge } from '../../../shared/ui';
import { AuditRow } from '../models/audit.audit-row';
import { Verification } from '../models/audit.verification';
import { NxDatePipe, TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/** Immutable, hash-chained audit log: search, export and integrity verification. */
@Component({
  selector: 'nx-audit',
  imports: [FormsModule, AlertBox, StatusBadge, TranslatePipe, NxDatePipe],
  templateUrl: './audit-page.html',
  styleUrl: './audit-page.scss',
})
export class AuditPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly prefixes = [
    'user.login',
    'user.mfa',
    'user.lifecycle',
    'admin.',
    'oidc.',
    'privacy.',
    'governance.',
    'connector.',
  ];
  protected readonly page = signal<Paged<AuditRow> | null>(null);
  protected readonly types = signal<string[]>([]);
  protected readonly verification = signal<Verification | null>(null);
  protected readonly expanded = signal<number | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected f = { type: '', outcome: '', actor: '', target: '', search: '', from: '', to: '' };

  async ngOnInit(): Promise<void> {
    await this.load(1);
    this.types.set(await this.api.get<string[]>(API.admin.auditEventTypes));
  }

  private query(): Record<string, string | undefined> {
    return {
      type: this.f.type || undefined,
      outcome: this.f.outcome || undefined,
      actor: this.f.actor || undefined,
      target: this.f.target || undefined,
      search: this.f.search || undefined,
      from: this.f.from ? new Date(this.f.from + 'T00:00:00').toISOString() : undefined,
      to: this.f.to ? new Date(this.f.to + 'T23:59:59').toISOString() : undefined,
    };
  }

  async load(page: number): Promise<void> {
    this.page.set(await this.api.get<Paged<AuditRow>>(API.admin.audit, { ...this.query(), page, pageSize: 50 }));
  }

  protected async verify(): Promise<void> {
    this.busy.set(true);
    try {
      this.verification.set(await this.api.get<Verification>(API.admin.auditVerify));
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected exportCsv(): void {
    const params = new URLSearchParams(Object.entries(this.query()).filter((e): e is [string, string] => !!e[1]));
    download(`${API.admin.auditExport}?${params}`);
  }

  protected pretty(data: string | null): string {
    if (!data) return '(no data)';
    try {
      return JSON.stringify(JSON.parse(data), null, 2);
    } catch {
      return data;
    }
  }
}
