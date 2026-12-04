import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AdminRole } from '../../../core/models';
import { AgoPipe, AlertBox, StatusBadge, WordsPipe } from '../../../shared/ui';
import { UserDetail } from '../models/user-detail.user-detail';
import { Entitlement } from '../models/user-detail.entitlement';
import { Session } from '../models/user-detail.session';
import { AppSummary } from '../models/user-detail.app-summary';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-user-detail',
  imports: [FormsModule, RouterLink, AgoPipe, AlertBox, StatusBadge, WordsPipe, TranslatePipe, NxDatePipe],
  templateUrl: './user-detail-page.html',
  styleUrl: './user-detail-page.scss',
})
export class UserDetailPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  readonly id = input.required<string>();

  protected readonly user = signal<UserDetail | null>(null);
  protected readonly entitlements = signal<Entitlement[]>([]);
  protected readonly sessions = signal<Session[]>([]);
  protected readonly apps = signal<AppSummary[]>([]);
  protected readonly roles = signal<{ id: string; name: string }[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form = {
    displayName: '',
    givenName: '',
    familyName: '',
    department: '',
    jobTitle: '',
    phoneNumber: '',
    adminRole: 'None' as AdminRole,
    emailConfirmed: false,
    managerId: null as string | null,
  };
  protected assign = { appId: null as string | null, roleId: null as string | null, expires: '' };

  async ngOnInit(): Promise<void> {
    await this.refresh();
    if (this.store.isAdmin()) this.apps.set(await this.api.get<AppSummary[]>(API.admin.apps));
  }

  private async refresh(): Promise<void> {
    const [u, e, s] = await Promise.all([
      this.api.get<UserDetail>(API.admin.user(this.id())),
      this.api.get<Entitlement[]>(API.admin.userAction(this.id(), 'entitlements')),
      this.api.get<Session[]>(API.admin.sessions, { userId: this.id() }),
    ]);
    this.user.set(u);
    this.entitlements.set(e);
    this.sessions.set(s);
    this.form = {
      displayName: u.displayName ?? '',
      givenName: u.givenName ?? '',
      familyName: u.familyName ?? '',
      department: u.department ?? '',
      jobTitle: u.jobTitle ?? '',
      phoneNumber: u.phoneNumber ?? '',
      adminRole: u.adminRole,
      emailConfirmed: u.emailConfirmed,
      managerId: u.manager?.id ?? null,
    };
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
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

  protected isFuture(date: string): boolean {
    return new Date(date).getTime() > Date.now();
  }

  protected save(): Promise<void> {
    return this.run(() => this.api.put(API.admin.user(this.id()), this.form), 'Saved.');
  }

  protected lifecycle(action: 'suspend' | 'reactivate' | 'deprovision'): Promise<void> | void {
    if (action !== 'reactivate') {
      const reason = prompt(
        action === 'suspend'
          ? t('Reason for suspension')
          : t('Reason for deprovisioning (leaver). All access will be removed.'),
      );
      if (reason === null) return;
      return this.run(
        () => this.api.post(API.admin.userAction(this.id(), action), { reason }),
        `User ${action === 'suspend' ? 'suspended' : 'deprovisioned'}.`,
      );
    }
    return this.run(() => this.api.post(API.admin.userAction(this.id(), 'reactivate')), tk('User reactivated.'));
  }

  protected act(path: string, success: string, confirmFirst = false): Promise<void> | void {
    if (confirmFirst && !confirm(t('Are you sure?'))) return;
    return this.run(() => this.api.post(API.admin.userAction(this.id(), path)), success);
  }

  protected async loadRoles(appId: string | null): Promise<void> {
    this.assign.roleId = null;
    // Application roles are owned by the Directory service.
    this.roles.set(appId ? await this.api.get<{ id: string; name: string }[]>(API.admin.appRoles(appId)) : []);
  }

  protected assignRole(): Promise<void> {
    const expiresAt = this.assign.expires ? new Date(this.assign.expires + 'T23:59:59Z').toISOString() : null;
    return this.run(
      () => this.api.post(API.admin.userRoles(this.id()), { appRoleId: this.assign.roleId, expiresAt }),
      tk('Role assigned.'),
    );
  }

  protected removeRole(assignmentId: string): Promise<void> {
    return this.run(() => this.api.delete(API.admin.userRole(this.id(), assignmentId)), tk('Role removed.'));
  }

  protected revokeSession(id: string): Promise<void> {
    return this.run(() => this.api.delete(API.admin.session(id)), tk('Session revoked.'));
  }
}
