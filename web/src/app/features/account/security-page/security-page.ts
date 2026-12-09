import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { TenantService } from '../../../core/tenant.service';
import { AuthStore } from '../../../core/auth.store';
import { createCredential } from '../../../core/create-credential';
import { webauthnSupported } from '../../../core/webauthn-supported';
import { RecoveryCodes } from '../../../shared/recovery-codes/recovery-codes';
import { BiometricsCard } from '../biometrics-card/biometrics-card';
import { OtpCard } from '../otp-card/otp-card';
import { ConnectedAppsCard } from '../connected-apps-card/connected-apps-card';
import { TotpEnroll } from '../../../shared/totp-enroll/totp-enroll';
import { TotpEnrolled } from '../../../shared/totp-enrolled';
import { AgoPipe, AlertBox } from '../../../shared/ui';
import { Security } from '../models/security.security';
import { PasswordStatus } from '../models/security.password-status';
import { TotpStatus } from '../models/security.totp-status';
import { LinkedAccounts } from '../models/security.linked-accounts';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { PlatformModules } from '../../../core/platform-modules.service';

@Component({
  selector: 'nx-security',
  imports: [
    FormsModule,
    AgoPipe,
    AlertBox,
    TotpEnroll,
    RecoveryCodes,
    BiometricsCard,
    OtpCard,
    ConnectedAppsCard,
    TranslatePipe,
    NxDatePipe,
  ],
  templateUrl: './security-page.html',
  styleUrl: './security-page.scss',
})
export class SecurityPage implements OnInit {
  private readonly api = inject(Api);
  private readonly store = inject(AuthStore);
  private readonly tenants = inject(TenantService);
  /** Each credential section needs its module (Nexid:Modules): totp, passkey, federation. */
  protected readonly modules = inject(PlatformModules);
  readonly linked = input<string>();
  protected readonly linkedParam = this.linked;

  protected readonly passkeysSupported = webauthnSupported();
  protected readonly security = signal<Security | null>(null);
  protected readonly busy = signal(false);
  protected readonly enrolling = signal(false);
  protected readonly codes = signal<string[] | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected pwd = { current: '', next: '' };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  /** Each credential type is owned by its own service; the page composes them. */
  private async refresh(): Promise<void> {
    // A module that is not deployed contributes an empty section instead of a failed request.
    await this.modules.load();
    const [password, totp, passkeys, linked] = await Promise.all([
      this.api.get<PasswordStatus>(API.account.password),
      this.modules.has('totp')
        ? this.api.get<TotpStatus>(API.account.totp)
        : Promise.resolve<TotpStatus>({ enabled: false, recoveryCodesLeft: 0 }),
      this.modules.has('passkey')
        ? this.api.get<Security['passkeys']>(API.account.passkeys)
        : Promise.resolve<Security['passkeys']>([]),
      this.modules.has('federation')
        ? this.api.get<LinkedAccounts>(API.account.externalLogins)
        : Promise.resolve<LinkedAccounts>({ links: [], availableProviders: [] }),
    ]);
    this.security.set({
      hasPassword: password.hasPassword,
      directoryManaged: password.directoryManaged,
      totpEnabled: totp.enabled,
      recoveryCodesLeft: totp.recoveryCodesLeft,
      passkeys,
      externalLogins: linked.links,
      availableProviders: linked.availableProviders,
    });
  }

  private async act(action: () => Promise<unknown>, success?: string): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    try {
      await action();
      if (success) {
        this.ok.set(true);
        this.message.set(success);
      }
      await this.refresh();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  protected addPasskey(): Promise<void> {
    return this.act(async () => {
      const { flowId, options } = await this.api.post<{ flowId: string; options: Record<string, unknown> }>(
        API.account.passkeyOptions,
      );
      const credential = await createCredential(options);
      const nickname = prompt(t('Name this passkey (e.g. "MacBook Touch ID")')) || null;
      await this.api.post(API.account.passkeys, { flowId, credential, nickname, pendingToken: null });
      await this.store.load(true);
    }, tk('Passkey added.'));
  }

  protected rename(id: string, current: string): Promise<void> | void {
    const nickname = prompt(t('New name'), current);
    if (!nickname) return;
    return this.act(() => this.api.patch(API.account.passkey(id), { nickname }));
  }

  protected removePasskey(id: string): Promise<void> | void {
    if (!confirm(t('Remove this passkey? You will no longer be able to sign in with it.'))) return;
    return this.act(() => this.api.delete(API.account.passkey(id)), tk('Passkey removed.'));
  }

  protected async onEnrolled(result: TotpEnrolled): Promise<void> {
    this.codes.set(result.recoveryCodes);
    this.enrolling.set(false);
    await this.refresh();
    await this.store.load(true);
  }

  protected regenerate(): Promise<void> | void {
    if (!confirm(t('Generate new recovery codes? Existing codes stop working.'))) return;
    return this.act(async () =>
      this.codes.set((await this.api.post<{ recoveryCodes: string[] }>(API.account.recoveryCodes)).recoveryCodes),
    );
  }

  protected disableTotp(): Promise<void> | void {
    if (!confirm(t('Remove your authenticator app?'))) return;
    return this.act(() => this.api.delete(API.account.totp), tk('Authenticator app removed.'));
  }

  protected changePassword(): Promise<void> {
    return this.act(async () => {
      await this.api.post(API.account.password, { currentPassword: this.pwd.current, newPassword: this.pwd.next });
      this.pwd = { current: '', next: '' };
    }, tk('Password updated. Other sessions were signed out.'));
  }

  protected unlink(linkId: string): Promise<void> | void {
    if (!confirm(t('Unlink this account?'))) return;
    return this.act(() => this.api.delete(API.account.externalLogin(linkId)), tk('Account unlinked.'));
  }

  protected linkUrl(providerId: string): string {
    return `${API.auth.external(providerId)}?mode=link&tenant=${encodeURIComponent(this.tenants.slug() ?? '')}&returnUrl=%2Faccount%2Fsecurity`;
  }
}
