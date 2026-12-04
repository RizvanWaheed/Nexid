import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AgoPipe, AlertBox, StatusBadge } from '../../../shared/ui';
import { UserPicker } from '../user-picker/user-picker';
import { Campaign } from '../models/governance.campaign';
import { CampaignDetail } from '../models/governance.campaign-detail';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-reviews',
  imports: [FormsModule, AgoPipe, AlertBox, StatusBadge, UserPicker, TranslatePipe, NxDatePipe],
  templateUrl: './reviews-page.html',
  styleUrl: './reviews-page.scss',
})
export class ReviewsPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly campaigns = signal<Campaign[]>([]);
  protected readonly detail = signal<CampaignDetail | null>(null);
  protected readonly apps = signal<{ id: string; displayName: string }[]>([]);
  protected readonly groups = signal<{ id: string; name: string }[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected scope: { app?: string; group?: string } | null = null;
  protected form = { name: '', reviewerId: null as string | null, due: '', revokeUndecided: false };

  async ngOnInit(): Promise<void> {
    const [c, a, g] = await Promise.all([
      this.api.get<Campaign[]>(API.admin.reviews),
      this.api.get<{ id: string; displayName: string }[]>(API.admin.apps),
      this.api.get<{ id: string; name: string }[]>(API.admin.groups),
    ]);
    this.campaigns.set(c);
    this.apps.set(a);
    this.groups.set(g);
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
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

  protected create(): Promise<void> {
    return this.run(async () => {
      await this.api.post(API.admin.reviews, {
        name: this.form.name,
        applicationId: this.scope?.app ?? null,
        groupId: this.scope?.group ?? null,
        reviewerId: this.form.reviewerId,
        dueAt: new Date(this.form.due + 'T23:59:59Z').toISOString(),
        revokeUndecided: this.form.revokeUndecided,
      });
      this.form = { name: '', reviewerId: null, due: '', revokeUndecided: false };
      this.scope = null;
    }, tk('Campaign launched. The reviewer sees it under Account → Access.'));
  }

  protected async open(id: string): Promise<void> {
    this.detail.set(await this.api.get<CampaignDetail>(API.admin.review(id)));
  }

  protected async decideItem(campaignId: string, itemId: string, decision: 'Keep' | 'Revoke'): Promise<void> {
    await this.run(
      () => this.api.post(API.admin.reviewItem(itemId), { decision, comment: null }),
      tk('Decision recorded.'),
    );
    await this.open(campaignId);
  }

  protected close(c: Campaign): Promise<void> | void {
    if (
      !confirm(
        t(
          c.revokeUndecided
            ? t('Close "{name}" and revoke access marked for removal (including undecided items)?', { name: c.name })
            : t('Close "{name}" and revoke access marked for removal?', { name: c.name }),
        ),
      )
    )
      return;
    return this.run(() => this.api.post(API.admin.reviewClose(c.id)), tk('Campaign closed and decisions applied.'));
  }
}
