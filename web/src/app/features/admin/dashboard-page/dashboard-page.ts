import { DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { Summary } from '../models/dashboard.summary';
import { License } from '../models/dashboard.license';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { publicEndpoints } from '../../../core/public-endpoints';

@Component({
  selector: 'nx-dashboard',
  imports: [RouterLink, DecimalPipe, TranslatePipe],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.scss',
})
export class DashboardPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly summary = signal<Summary | null>(null);
  protected readonly license = signal<License | null>(null);
  protected readonly endpoints = publicEndpoints();

  async ngOnInit(): Promise<void> {
    const [summary, license] = await Promise.all([
      this.api.get<Summary>(API.admin.report('summary')),
      this.api.get<License>(API.admin.tenantSection('license')),
    ]);
    this.summary.set(summary);
    this.license.set(license);
  }

  protected usage(l: License): number {
    return l.maxActiveIdentities ? Math.min(100, (l.activeIdentities / l.maxActiveIdentities) * 100) : 0;
  }
}
