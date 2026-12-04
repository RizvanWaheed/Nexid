import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { Paged } from '../../../core/models';
import { PickedUser } from '../models/picked-user';
import { TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/** Type-ahead user search used for owners, reviewers and group membership. */
@Component({
  selector: 'nx-user-picker',
  imports: [FormsModule, TranslatePipe],
  templateUrl: './user-picker.html',
  styleUrl: './user-picker.scss',
})
export class UserPicker {
  private readonly api = inject(Api);
  readonly placeholder = input<string>(tk('Search users…'));
  readonly picked = output<PickedUser>();
  protected readonly results = signal<PickedUser[]>([]);
  protected term = '';
  private timer?: ReturnType<typeof setTimeout>;

  protected search(): void {
    clearTimeout(this.timer);
    if (this.term.trim().length < 2) {
      this.results.set([]);
      return;
    }
    this.timer = setTimeout(async () => {
      const page = await this.api.get<Paged<PickedUser>>(API.admin.users, {
        search: this.term,
        status: 'Active',
        pageSize: 8,
      });
      this.results.set(page.items);
    }, 250);
  }

  protected pick(user: PickedUser): void {
    this.picked.emit(user);
    this.term = user.displayName ?? user.userName;
    this.results.set([]);
  }
}
