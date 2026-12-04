import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { TenantService } from '../../../core/tenant.service';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { locale, TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-forgot-password',
  imports: [FormsModule, RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './forgot-password-page.html',
  styleUrl: './forgot-password-page.scss',
})
export class ForgotPasswordPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  private readonly tenants = inject(TenantService);
  readonly tenant = input<string>();
  protected readonly busy = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);
  protected email = '';

  async ngOnInit(): Promise<void> {
    await this.ctxService.load(this.tenant() ?? this.tenants.slug());
  }

  protected async send(): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.post(API.auth.passwordForgot, { email: this.email, locale: locale() });
      this.sent.set(true);
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
