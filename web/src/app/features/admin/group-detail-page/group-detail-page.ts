import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AlertBox, StatusBadge, WordsPipe } from '../../../shared/ui';
import { PickedUser } from '../models/picked-user';
import { UserPicker } from '../user-picker/user-picker';
import { GroupDetail } from '../models/group-detail.group-detail';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-group-detail',
  imports: [FormsModule, RouterLink, AlertBox, StatusBadge, WordsPipe, UserPicker, TranslatePipe, NxDatePipe],
  templateUrl: './group-detail-page.html',
  styleUrl: './group-detail-page.scss',
})
export class GroupDetailPage implements OnInit {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);
  readonly id = input.required<string>();
  protected readonly group = signal<GroupDetail | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form = { name: '', description: '', requestable: false, ownerUserId: null as string | null };
  protected expires = '';

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    const g = await this.api.get<GroupDetail>(API.admin.group(this.id()));
    this.group.set(g);
    this.form = {
      name: g.name,
      description: g.description ?? '',
      requestable: g.requestable,
      ownerUserId: g.ownerUserId,
    };
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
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

  protected save(): Promise<void> {
    return this.run(() => this.api.put(API.admin.group(this.id()), this.form), 'Saved.');
  }

  protected add(user: PickedUser): Promise<void> {
    const expiresAt = this.expires ? new Date(this.expires + 'T23:59:59Z').toISOString() : null;
    return this.run(
      () => this.api.post(API.admin.groupMembers(this.id()), { userIds: [user.id], expiresAt }),
      `${user.displayName ?? user.userName} added.`,
    );
  }

  protected removeMember(userId: string): Promise<void> {
    return this.run(() => this.api.delete(API.admin.groupMember(this.id(), userId)), tk('Member removed.'));
  }

  protected unassign(assignmentId: string): Promise<void> {
    return this.run(() => this.api.delete(API.admin.groupRole(this.id(), assignmentId)), tk('Role removed.'));
  }

  protected async remove(): Promise<void> {
    if (!confirm(t('Delete this group? Role grants through it are removed.'))) return;
    try {
      await this.api.delete(API.admin.group(this.id()));
      await this.router.navigate(['/admin/groups']);
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
