import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AdminRole, Paged, UserStatus } from '../../../core/models';
import { AgoPipe, AlertBox, StatusBadge, WordsPipe } from '../../../shared/ui';
import { UserRow } from '../models/users.user-row';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-users',
  imports: [FormsModule, AgoPipe, AlertBox, StatusBadge, WordsPipe, TranslatePipe],
  templateUrl: './users-page.html',
  styleUrl: './users-page.scss',
})
export class UsersPage implements OnInit {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);
  protected readonly page = signal<Paged<UserRow> | null>(null);
  protected readonly creating = signal(false);
  protected readonly error = signal<string | null>(null);
  protected search = '';
  protected status: UserStatus | null = null;
  protected form = {
    email: '',
    displayName: '',
    department: '',
    jobTitle: '',
    adminRole: 'None' as AdminRole,
    sendInvitation: true,
  };

  async ngOnInit(): Promise<void> {
    await this.load(1);
  }

  protected pages(): number {
    const p = this.page();
    return p ? Math.max(1, Math.ceil(p.total / p.pageSize)) : 1;
  }

  async load(page: number): Promise<void> {
    this.page.set(
      await this.api.get<Paged<UserRow>>(API.admin.users, {
        search: this.search,
        status: this.status,
        page,
        pageSize: 25,
      }),
    );
  }

  protected open(id: string): void {
    void this.router.navigate(['/admin/users', id]);
  }

  protected async create(): Promise<void> {
    this.error.set(null);
    try {
      const { id } = await this.api.post<{ id: string }>(API.admin.users, {
        ...this.form,
        givenName: null,
        familyName: null,
        password: null,
      });
      await this.router.navigate(['/admin/users', id]);
    } catch (err) {
      this.error.set(problemMessage(err));
    }
  }
}
