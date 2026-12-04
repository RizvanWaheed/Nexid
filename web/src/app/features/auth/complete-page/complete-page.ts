import { Component, OnInit, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TenantService } from '../../../core/tenant.service';
import { problemMessage } from '../../../core/problem-message';
import { SignInFlow } from '../../../core/signin';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe, tk } from '../../../core/i18n';

/**
 * Landing page of the federation callback. The Federation service puts the first-factor assertion in the URL fragment
 * (never sent to servers, not logged by proxies); it is removed from history before being exchanged for a session.
 */
@Component({
  selector: 'nx-login-complete',
  imports: [RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './complete-page.html',
  styleUrl: './complete-page.scss',
})
export class LoginCompletePage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly flow = inject(SignInFlow);
  private readonly tenants = inject(TenantService);

  readonly tenant = input<string>();
  readonly returnUrl = input<string>();
  protected readonly error = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    const assertion = new URLSearchParams(location.hash.replace(/^#/, '')).get('assertion');
    history.replaceState(history.state, '', location.pathname + location.search);
    if (!assertion) {
      this.error.set(tk('The sign-in response was incomplete. Please try again.'));
      return;
    }
    try {
      await this.ctxService.load(this.tenant() ?? this.tenants.slug(), this.returnUrl());
      await this.flow.establish(assertion, this.returnUrl());
    } catch (err) {
      this.error.set(problemMessage(err));
    }
  }
}
