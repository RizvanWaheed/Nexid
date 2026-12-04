import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { TenantService } from '../../../core/tenant.service';
import { problemMessage } from '../../../core/problem-message';
import { SignInFlow } from '../../../core/signin';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { locale, t, tk, TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-register',
  imports: [FormsModule, RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './register-page.html',
  styleUrl: './register-page.scss',
})
export class RegisterPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  private readonly flow = inject(SignInFlow);
  private readonly tenants = inject(TenantService);

  readonly tenant = input<string>();
  readonly returnUrl = input<string>();

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly done = signal(false);
  protected displayName = '';
  protected email = '';
  protected password = '';
  protected accept = false;

  protected readonly policyHint = computed(() => {
    const p = this.ctxService.context()?.passwordPolicy;
    if (!p) return '';
    const parts = [t('At least {minLength} characters', { minLength: p.minLength })];
    if (p.requireUppercase) parts.push(tk('an uppercase letter'));
    if (p.requireLowercase) parts.push(tk('a lowercase letter'));
    if (p.requireDigit) parts.push('a digit');
    if (p.requireSymbol) parts.push('a symbol');
    return parts.join(', ') + (p.hibpEnabled ? tk('. Passwords found in known breaches are rejected.') : '.');
  });

  async ngOnInit(): Promise<void> {
    await this.ctxService.load(this.tenant() ?? this.tenants.slug(), this.returnUrl());
  }

  protected async register(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const result = await this.api.post<{ status: string; assertion: string | null }>(API.auth.passwordRegister, {
        email: this.email,
        password: this.password,
        displayName: this.displayName || null,
        acceptTerms: this.accept,
        locale: locale(),
      });
      if (result.status === 'ok' && result.assertion) {
        await this.flow.establish(result.assertion, this.returnUrl(), false);
      } else {
        this.done.set(true);
      }
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
