import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AlertBox, WordsPipe } from '../../../shared/ui';
import { availableLocales, NxDatePipe, TranslatePipe, tk, useLocale } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-profile',
  imports: [FormsModule, AlertBox, WordsPipe, TranslatePipe, NxDatePipe],
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.scss',
})
export class ProfilePage implements OnInit {
  protected readonly store = inject(AuthStore);
  private readonly api = inject(Api);
  protected readonly busy = signal(false);
  protected readonly ok = signal(false);
  protected readonly message = signal<string | null>(null);
  /** Languages the organisation offers, in native names. */
  protected readonly languages = availableLocales;
  protected form = { displayName: '', givenName: '', familyName: '', phoneNumber: '', locale: null as string | null };

  ngOnInit(): void {
    const me = this.store.me();
    if (me)
      this.form = {
        displayName: me.displayName,
        givenName: me.givenName ?? '',
        familyName: me.familyName ?? '',
        phoneNumber: me.phoneNumber ?? '',
        locale: me.locale,
      };
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.put(API.account.me, this.form);
      await this.store.load(true);
      if (this.form.locale) await useLocale(this.form.locale);
      this.ok.set(true);
      this.message.set(tk('Profile saved.'));
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
