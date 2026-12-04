import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { download } from '../../../core/download';
import { AgoPipe, StatusBadge, WordsPipe } from '../../../shared/ui';
import { Report } from '../models/reports.report';
import { UserRow } from '../models/reports.user-row';
import { EntitlementRow } from '../models/reports.entitlement-row';
import { NxDatePipe, TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-reports',
  imports: [FormsModule, RouterLink, AgoPipe, StatusBadge, WordsPipe, TranslatePipe, NxDatePipe],
  templateUrl: './reports-page.html',
  styleUrl: './reports-page.scss',
})
export class ReportsPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly report = signal<Report>('no-mfa');
  protected readonly users = signal<UserRow[]>([]);
  protected readonly entitlements = signal<EntitlementRow[]>([]);
  protected days = 90;

  async ngOnInit(): Promise<void> {
    await this.show('no-mfa');
  }

  protected async show(report: Report): Promise<void> {
    this.report.set(report);
    if (report === 'entitlements')
      this.entitlements.set(await this.api.get<EntitlementRow[]>(API.admin.report('entitlements')));
    else
      this.users.set(
        await this.api.get<UserRow[]>(
          API.admin.report(report),
          report === 'inactive' ? { days: this.days } : undefined,
        ),
      );
  }

  protected exportCsv(): void {
    const extra = this.report() === 'inactive' ? `&days=${this.days}` : '';
    download(`${API.admin.report(this.report())}?format=csv${extra}`);
  }
}
