import { Component, input } from '@angular/core';
import { t } from '../../core/i18n';

@Component({
  selector: 'nx-status',
  templateUrl: './status-badge.html',
  styleUrl: './status-badge.scss',
})
export class StatusBadge {
  readonly value = input.required<string | boolean | null | undefined>();
  readonly trueLabel = input('Yes');
  readonly falseLabel = input('No');

  protected label(): string {
    const v = this.value();
    if (typeof v === 'boolean') return t(v ? this.trueLabel() : this.falseLabel());
    return t((v ?? '—').replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  protected tone(): string {
    const v = this.value();
    if (typeof v === 'boolean') return v ? 'badge ok' : 'badge';
    switch (v) {
      case 'Active':
      case 'Approved':
      case 'Completed':
      case 'Succeeded':
      case 'Success':
      case 'Keep':
      case 'Open':
        return 'badge ok';
      case 'Suspended':
      case 'Pending':
      case 'InProgress':
      case 'Received':
        return 'badge warn';
      case 'Deprovisioned':
      case 'Rejected':
      case 'Failed':
      case 'Failure':
      case 'Revoke':
        return 'badge bad';
      case 'TenantAdmin':
      case 'Auditor':
        return 'badge info';
      default:
        return 'badge';
    }
  }
}
