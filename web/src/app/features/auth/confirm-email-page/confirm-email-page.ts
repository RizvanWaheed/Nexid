import { Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-confirm-email',
  imports: [RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './confirm-email-page.html',
  styleUrl: './confirm-email-page.scss',
})
export class ConfirmEmailPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  readonly tenant = input<string>();
  readonly uid = input<string>();
  readonly token = input<string>();
  protected readonly busy = signal(true);
  protected readonly ok = signal(false);
  protected readonly message = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      await this.ctxService.load(this.tenant());
      await this.api.post(API.auth.passwordConfirmEmail, { userId: this.uid(), token: this.token() });
      this.ok.set(true);
      this.message.set(tk('Your e-mail address is confirmed.'));
    } catch (err) {
      this.message.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
