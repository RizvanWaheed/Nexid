import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AlertBox, WordsPipe } from '../../../shared/ui';
import { GroupRow } from '../models/groups.group-row';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-groups',
  imports: [FormsModule, AlertBox, WordsPipe, TranslatePipe],
  templateUrl: './groups-page.html',
  styleUrl: './groups-page.scss',
})
export class GroupsPage implements OnInit {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);
  protected readonly groups = signal<GroupRow[]>([]);
  protected readonly error = signal<string | null>(null);
  protected search = '';
  protected name = '';
  protected description = '';
  protected requestable = false;

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  protected async load(): Promise<void> {
    this.groups.set(await this.api.get<GroupRow[]>(API.admin.groups, { search: this.search }));
  }

  protected open(id: string): void {
    void this.router.navigate(['/admin/groups', id]);
  }

  protected async create(): Promise<void> {
    try {
      const { id } = await this.api.post<{ id: string }>(API.admin.groups, {
        name: this.name,
        description: this.description || null,
        requestable: this.requestable,
        ownerUserId: null,
      });
      await this.router.navigate(['/admin/groups', id]);
    } catch (err) {
      this.error.set(problemMessage(err));
    }
  }
}
