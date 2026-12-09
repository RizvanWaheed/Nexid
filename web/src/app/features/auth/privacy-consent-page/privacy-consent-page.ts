import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { SignInFlow } from '../../../core/signin';
import { AlertBox } from '../../../shared/ui';
import { AuthContextService } from '../auth-context.service';
import { AuthLayout } from '../auth-layout/auth-layout';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { ConsentPurpose } from '../../../core/models';

/**
 * After sign-in: the organisation's processing purposes the user has not answered (or answered for an older version).
 * Nothing is pre-ticked (consent is opt-in); "Decide later" asks again at the next sign-in.
 */
@Component({
  selector: 'nx-privacy-consent',
  imports: [FormsModule, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './privacy-consent-page.html',
})
export class PrivacyConsentPage implements OnInit {
  protected readonly ctxService = inject(AuthContextService);
  private readonly api = inject(Api);
  private readonly flow = inject(SignInFlow);
  readonly tenant = input<string>();
  readonly returnUrl = input<string>();
  protected readonly busy = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly purposes = signal<ConsentPurpose[]>([]);
  protected choices: Record<string, boolean> = {};

  async ngOnInit(): Promise<void> {
    try {
      await this.ctxService.load(this.tenant());
      const pending = await this.api.get<ConsentPurpose[]>(API.account.consentsPending);
      if (!pending.length) {
        this.flow.continue(this.returnUrl());
        return;
      }
      this.purposes.set(pending);
      this.choices = Object.fromEntries(pending.map(p => [p.key, false]));
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.put(API.account.consents, {
        choices: this.purposes().map(p => ({ key: p.key, granted: !!this.choices[p.key] })),
        source: 'sign-in',
      });
      this.flow.continue(this.returnUrl());
    } catch (err) {
      this.error.set(problemMessage(err));
      this.busy.set(false);
    }
  }

  protected later(): void {
    this.flow.continue(this.returnUrl());
  }
}
