import { Component, computed, input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthLayout } from '../../auth/auth-layout/auth-layout';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/**
 * OAuth 2.0 device authorization (RFC 8628) confirmation. The OAuth service validates the user code at /connect/verify
 * and redirects here with the application and scopes; the decision is posted back as a top-level form (SameSite=Lax).
 */
@Component({
  selector: 'nx-device',
  imports: [FormsModule, AuthLayout, TranslatePipe],
  templateUrl: './device-page.html',
  styleUrl: './device-page.scss',
})
export class DevicePage {
  protected readonly endpoints = API;
  // eslint-disable-next-line @angular-eslint/no-input-rename -- bound from the RFC 8628 query parameter name
  readonly user_code = input<string>();
  readonly app = input<string>();
  readonly scopes = input<string>();
  readonly status = input<string>();
  readonly reason = input<string>();
  readonly error = input<string>();
  protected readonly scopeList = computed(() =>
    (this.scopes() ?? '').split(' ').filter((s: string) => s && s !== 'openid'),
  );
}
