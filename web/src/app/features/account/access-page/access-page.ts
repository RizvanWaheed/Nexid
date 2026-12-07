import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AgoPipe, AlertBox, StatusBadge } from '../../../shared/ui';
import { Entitlement } from '../models/access.entitlement';
import { CatalogItem } from '../models/access.catalog-item';
import { MyRequest } from '../models/access.my-request';
import { Approval } from '../models/access.approval';
import { ReviewItem } from '../models/access.review-item';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { PlatformModules } from '../../../core/platform-modules.service';

/** Self-service IGA: current entitlements, request catalog, owner approvals and reviewer certifications. */
@Component({
  selector: 'nx-access',
  imports: [FormsModule, AgoPipe, AlertBox, StatusBadge, TranslatePipe, NxDatePipe],
  templateUrl: './access-page.html',
  styleUrl: './access-page.scss',
})
export class AccessPage implements OnInit {
  private readonly api = inject(Api);
  private readonly modules = inject(PlatformModules);
  /** Requests, approvals and reviews come from the governance module; entitlements from the directory (core). */
  protected readonly governance = signal(true);
  protected readonly entitlements = signal<Entitlement[]>([]);
  protected readonly catalog = signal<CatalogItem[]>([]);
  protected readonly requests = signal<MyRequest[]>([]);
  protected readonly approvals = signal<Approval[]>([]);
  protected readonly reviews = signal<ReviewItem[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected selected: CatalogItem | null = null;
  protected days: number | null = null;
  protected justification = '';

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    await this.modules.load();
    const governance = this.modules.has('governance');
    this.governance.set(governance);
    const none = <T>(): Promise<T[]> => Promise.resolve([]);
    const [ent, cat, req, appr, rev] = await Promise.all([
      this.api.get<Entitlement[]>(API.account.entitlements),
      this.api.get<{ roles: CatalogItem[]; groups: CatalogItem[] }>(API.account.catalog),
      governance ? this.api.get<MyRequest[]>(API.account.accessRequests) : none<MyRequest>(),
      governance ? this.api.get<Approval[]>(API.account.approvals) : none<Approval>(),
      governance ? this.api.get<ReviewItem[]>(API.account.reviews) : none<ReviewItem>(),
    ]);
    this.entitlements.set(ent);
    this.catalog.set([...cat.roles, ...cat.groups]);
    this.requests.set(req);
    this.approvals.set(appr);
    this.reviews.set(rev);
  }

  private async act(action: () => Promise<unknown>, success: string): Promise<void> {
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

  protected request(): Promise<void> {
    const item = this.selected!;
    return this.act(async () => {
      await this.api.post(API.account.accessRequests, {
        appRoleId: item.kind === 'app_role' ? item.id : null,
        groupId: item.kind === 'group' ? item.id : null,
        justification: this.justification,
        durationDays: this.days || null,
      });
      this.selected = null;
      this.justification = '';
      this.days = null;
    }, tk('Request submitted. You will be notified when it is decided.'));
  }

  protected cancel(id: string): Promise<void> {
    return this.act(() => this.api.post(API.account.accessRequestCancel(id)), tk('Request cancelled.'));
  }

  protected decide(id: string, approve: boolean): Promise<void> {
    const comment = approve ? null : prompt(t('Reason for rejection (optional)'));
    return this.act(
      () => this.api.post(API.account.approval(id), { approve, comment }),
      approve ? 'Approved.' : 'Rejected.',
    );
  }

  protected review(id: string, decision: 'Keep' | 'Revoke'): Promise<void> {
    return this.act(
      () => this.api.post(API.account.reviewItem(id), { decision, comment: null }),
      tk('Decision recorded.'),
    );
  }
}
