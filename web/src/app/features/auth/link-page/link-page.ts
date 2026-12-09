import { Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { SignInFlow } from '../../../core/signin';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { EMAIL_FLOW_KEY } from '../login-page/login-page';

/**
 * Landing page of a magic link (/login/link?tenant=…&token=…): redeems the link with the browser-held flow secret (a
 * same-browser link only works where it was requested) and continues like any other first factor.
 */
@Component({
  selector: 'nx-link',
  imports: [RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './link-page.html',
})
export class LinkPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  private readonly flow = inject(SignInFlow);
  readonly tenant = input<string>();
  readonly token = input<string>();
  protected readonly busy = signal(true);
  protected readonly message = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      await this.ctxService.load(this.tenant());
      let flowSecret: string | null = null;
      try {
        flowSecret =
          (JSON.parse(sessionStorage.getItem(EMAIL_FLOW_KEY) ?? 'null') as { secret?: string } | null)?.secret ?? null;
      } catch {
        flowSecret = null;
      }
      const r = await this.api.post<{ assertion: string; returnUrl: string | null }>(API.auth.linkRedeem, {
        token: this.token(),
        flowSecret,
      });
      try {
        sessionStorage.removeItem(EMAIL_FLOW_KEY);
      } catch {
        /* storage unavailable */
      }
      await this.flow.establish(r.assertion, r.returnUrl);
    } catch (err) {
      this.message.set(problemMessage(err));
      this.busy.set(false);
    }
  }
}
