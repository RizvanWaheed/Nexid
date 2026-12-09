import { Component, OnInit, inject, signal } from '@angular/core';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { NxDatePipe, TranslatePipe, tk } from '../../../core/i18n';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { ConnectedApp } from '../models/connected-apps.connected-app';

/** Applications the user signed in to through OpenID Connect; revoking ends their access and the tokens they hold. */
@Component({
  selector: 'nx-connected-apps-card',
  imports: [AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './connected-apps-card.html',
})
export class ConnectedAppsCard implements OnInit {
  private readonly api = inject(Api);
  protected readonly apps = signal<ConnectedApp[] | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    try {
      this.apps.set(await this.api.get<ConnectedApp[]>(API.account.connectedApps));
    } catch {
      this.apps.set(null);
    }
  }

  protected async revoke(app: ConnectedApp): Promise<void> {
    this.message.set(null);
    try {
      await this.api.delete(API.account.connectedApp(app.clientId));
      this.ok.set(true);
      this.message.set(tk('Access revoked.'));
      await this.refresh();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
