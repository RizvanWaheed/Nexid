import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-reset-password',
  imports: [FormsModule, RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './reset-password-page.html',
  styleUrl: './reset-password-page.scss',
})
export class ResetPasswordPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  readonly tenant = input<string>();
  readonly uid = input<string>();
  readonly token = input<string>();
  protected readonly busy = signal(false);
  protected readonly done = signal(false);
  protected readonly error = signal<string | null>(null);
  protected password = '';
  protected confirm = '';

  async ngOnInit(): Promise<void> {
    await this.ctxService.load(this.tenant());
  }

  protected async reset(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.post(API.auth.passwordReset, {
        userId: this.uid(),
        token: this.token(),
        password: this.password,
      });
      this.done.set(true);
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
