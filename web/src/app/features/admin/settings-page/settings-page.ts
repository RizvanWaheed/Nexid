import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { applyBranding } from '../../../core/apply-branding';
import { contrastText } from '../../../core/contrast-text';
import { Branding } from '../../../core/models';
import { AlertBox } from '../../../shared/ui';
import { PasswordPolicy } from '../models/settings.password-policy';
import { SessionPolicy } from '../models/settings.session-policy';
import { RegistrationPolicy } from '../models/settings.registration-policy';
import { TenantSettings } from '../models/settings.tenant-settings';
import { LocalizationPolicy } from '../models/settings.localization-policy';
import { Child } from '../models/settings.child';
import { Tab } from '../models/settings.tab';
import { AuthorizationSettings } from '../authorization-settings/authorization-settings';
import { DomainRoutes } from '../domain-routes/domain-routes';
import { SignInMethods } from '../models/settings.sign-in-methods';
import { Residency } from '../models/settings.residency';
import { PlatformModules } from '../../../core/platform-modules.service';
import { LOCALES, NxDatePipe, TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

@Component({
  selector: 'nx-settings',
  imports: [FormsModule, DecimalPipe, AlertBox, TranslatePipe, NxDatePipe, AuthorizationSettings, DomainRoutes],
  templateUrl: './settings-page.html',
  styleUrl: './settings-page.scss',
})
export class SettingsPage implements OnInit {
  private readonly api = inject(Api);
  private readonly store = inject(AuthStore);
  private readonly modules = inject(PlatformModules);
  private readonly allTabs: Tab[] = [
    tk('Organisation'),
    tk('Branding'),
    tk('Password policy'),
    tk('Sessions'),
    tk('Registration'),
    tk('Languages'),
    tk('Sign-in methods'),
    tk('Domain routing'),
    tk('Privacy & residency'),
    tk('Access control'),
    tk('Child tenants'),
  ];
  /** Access control needs the authorization decision service (authz-decision in Nexid:Modules). */
  protected readonly tabs = computed(() =>
    this.allTabs.filter(t => {
      if (t === 'Access control') return this.modules.has('authz-decision');
      if (t === 'Sign-in methods') return this.modules.has('otp');
      if (t === 'Domain routing') return this.modules.has('federation') || this.modules.has('saml');
      return true;
    }),
  );
  protected readonly tab = signal<Tab>('Organisation');
  protected readonly colors: {
    key: 'primaryColor' | 'accentColor' | 'backgroundColor' | 'surfaceColor' | 'textColor';
    label: string;
  }[] = [
    { key: 'primaryColor', label: tk('Primary') },
    { key: 'accentColor', label: tk('Accent') },
    { key: 'backgroundColor', label: tk('Background') },
    { key: 'surfaceColor', label: tk('Card') },
    { key: 'textColor', label: tk('Text') },
  ];
  protected readonly settings = signal<TenantSettings | null>(null);
  protected readonly children = signal<Child[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly contrast = contrastText;

  protected name = '';
  protected branding = {} as Branding;
  protected password = {} as PasswordPolicy;
  protected session = {} as SessionPolicy;
  protected registration = {} as RegistrationPolicy;
  protected readonly locales = LOCALES;
  protected localization: LocalizationPolicy = { defaultLocale: 'en', supportedLocales: [] };
  protected readonly offerAll = signal(true);
  protected domains = '';
  protected child = { name: '', slug: '', adminEmail: '' };
  protected signIn: SignInMethods = {
    emailMfa: false,
    smsMfa: false,
    pushMfa: false,
    magicLinks: false,
    emailCodes: false,
    magicLinkSameBrowser: true,
    pushNumberMatching: true,
    smsCountryCodes: [],
  };
  protected smsCountries = '';
  protected readonly residency = signal<Residency | null>(null);
  protected residencyDraft = { restrictTransfers: false, hosts: '' };

  protected canEdit(): boolean {
    return this.store.isAdmin();
  }

  async ngOnInit(): Promise<void> {
    const [s, children] = await Promise.all([
      this.api.get<TenantSettings>(API.admin.tenant),
      this.api.get<Child[]>(API.admin.tenantSection('children')),
    ]);
    this.settings.set(s);
    this.children.set(children);
    this.name = s.name;
    this.branding = { ...s.branding };
    this.password = { ...s.passwordPolicy };
    this.session = { ...s.sessionPolicy };
    this.registration = { ...s.registration };
    this.domains = s.registration.allowedEmailDomains.join(', ');
    this.localization = {
      defaultLocale: s.localization?.defaultLocale ?? 'en',
      supportedLocales: [...(s.localization?.supportedLocales ?? [])],
    };
    if (s.signInMethods) this.signIn = { ...s.signInMethods };
    this.smsCountries = this.signIn.smsCountryCodes.join(', ');
    void this.loadResidency();
    this.offerAll.set(
      this.localization.supportedLocales.length === 0 || this.localization.supportedLocales.length === LOCALES.length,
    );
  }

  protected async put(path: string, body: unknown): Promise<void> {
    try {
      await this.api.put(API.admin.tenantSection(path), body);
      this.ok.set(true);
      this.message.set(tk('Saved.'));
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  private async loadResidency(): Promise<void> {
    try {
      const r = await this.api.get<Residency>(API.admin.tenantSection('residency'));
      this.residency.set(r);
      this.residencyDraft = {
        restrictTransfers: r.policy.restrictTransfers,
        hosts: r.policy.allowedTransferHosts.join('\n'),
      };
    } catch {
      this.residency.set(null);
    }
  }

  protected saveSignIn(): Promise<void> {
    return this.put('sign-in-methods', {
      ...this.signIn,
      smsCountryCodes: this.smsCountries
        .split(',')
        .map(c => c.trim().replace(/^\+/, ''))
        .filter(Boolean),
    });
  }

  protected saveResidency(): Promise<void> {
    return this.put('residency', {
      restrictTransfers: this.residencyDraft.restrictTransfers,
      allowedTransferHosts: this.residencyDraft.hosts
        .split(/[\s,]+/)
        .map(h => h.trim())
        .filter(Boolean),
    });
  }

  protected async saveBranding(): Promise<void> {
    const clean = Object.fromEntries(Object.entries(this.branding).map(([k, v]) => [k, v === '' ? null : v]));
    await this.put('branding', clean);
    if (this.ok()) applyBranding(this.branding);
  }

  protected saveRegistration(): Promise<void> {
    return this.put('registration', {
      ...this.registration,
      allowedEmailDomains: this.domains
        .split(',')
        .map(d => d.trim())
        .filter(Boolean),
    });
  }

  protected offered(code: string): boolean {
    return this.offerAll() || this.localization.supportedLocales.includes(code);
  }

  protected setOfferAll(all: boolean): void {
    this.offerAll.set(all);
    this.localization.supportedLocales = all ? [] : [this.localization.defaultLocale];
  }

  protected toggleLocale(code: string, on: boolean): void {
    const list = this.localization.supportedLocales.filter(c => c !== code);
    this.localization.supportedLocales = on ? [...list, code] : list;
  }

  protected async saveLocalization(): Promise<void> {
    const supportedLocales = this.offerAll()
      ? []
      : [...new Set([this.localization.defaultLocale, ...this.localization.supportedLocales])];
    await this.put('localization', { defaultLocale: this.localization.defaultLocale, supportedLocales });
    if (this.ok()) await this.store.load(true); // re-applies the offered languages to this session
  }

  protected async createChild(): Promise<void> {
    try {
      await this.api.post(API.admin.tenantSection('children'), { ...this.child, adminDisplayName: null });
      this.child = { name: '', slug: '', adminEmail: '' };
      this.ok.set(true);
      this.message.set(
        tk('Child tenant created and administrator invited. Sign in again to see it in the tenant switcher.'),
      );
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
