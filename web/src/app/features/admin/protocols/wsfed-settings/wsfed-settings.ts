import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../../core/api';
import { problemMessage } from '../../../../core/problem-message';
import { AuthStore } from '../../../../core/auth.store';
import { AlertBox } from '../../../../shared/ui';
import { WsFedSettingsInput } from '../models/wsfed-settings-input';
import { WsFedView } from '../models/wsfed-view';
import { isNotFound } from '../is-not-found';
import { lines } from '../lines';
import { TranslatePipe, tk } from '../../../../core/i18n';
import { API } from '../../../../core/api-endpoints';
import { environment } from '../../../../../environments/environment';

/** WS-Federation passive relying party (WS-Federation service). */
@Component({
  selector: 'nx-wsfed-settings',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './wsfed-settings.html',
  styleUrl: './wsfed-settings.scss',
})
export class WsFedSettings implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  readonly appId = input.required<string>();
  readonly changed = output<void>();
  protected readonly view = signal<WsFedView | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form: WsFedSettingsInput = {
    realm: '',
    replyUrls: [],
    tokenType: 'Saml11',
    nameIdClaim: 'email',
    tokenLifetimeMinutes: 60,
  };
  protected replies = '';

  async ngOnInit(): Promise<void> {
    try {
      this.set(await this.api.get<WsFedView>(API.admin.appWsFed(this.appId())));
    } catch (err) {
      if (!isNotFound(err)) this.fail(err);
    }
  }

  private set(v: WsFedView): void {
    this.view.set(v);
    this.form = { ...v.settings };
    this.replies = v.settings.replyUrls.join('\n');
  }

  protected async save(): Promise<void> {
    this.message.set(null);
    try {
      this.set(
        await this.api.put<WsFedView>(API.admin.appWsFed(this.appId()), {
          ...this.form,
          replyUrls: lines(this.replies),
        }),
      );
      this.ok.set(true);
      this.message.set(tk('WS-Federation settings saved.'));
      this.changed.emit();
    } catch (err) {
      this.fail(err);
    }
  }

  private fail(err: unknown): void {
    this.ok.set(false);
    this.message.set(problemMessage(err));
  }
}
