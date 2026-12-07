import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { PROTOCOL_LABELS, PROTOCOL_MODULES } from '../../../core/models';
import { PlatformModules } from '../../../core/platform-modules.service';
import { AlertBox, WordsPipe } from '../../../shared/ui';
import { AppRow } from '../models/apps.app-row';
import { NewAppType } from '../models/apps.new-app-type';
import { TranslatePipe, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { environment } from '../../../../environments/environment';

const TYPES: NewAppType[] = [
  {
    id: 'web',
    label: tk('Web application'),
    hint: tk('OpenID Connect, confidential server-side app (authorization code + PKCE).'),
    protocol: 'Oidc',
    kind: 'Web',
  },
  {
    id: 'spa',
    label: tk('Single-page app'),
    hint: tk('OpenID Connect, public browser app (PKCE).'),
    protocol: 'Oidc',
    kind: 'SinglePage',
  },
  {
    id: 'native',
    label: 'Native / mobile / device',
    hint: tk('OpenID Connect, public client; device flow for TVs and CLIs.'),
    protocol: 'Oidc',
    kind: 'Native',
  },
  {
    id: 'machine',
    label: 'Machine-to-machine',
    hint: tk('OAuth 2.0 client credentials for services and APIs.'),
    protocol: 'OAuth',
    kind: 'Machine',
  },
  {
    id: 'saml',
    label: tk('SAML 2.0 service provider'),
    hint: tk('Salesforce, ServiceNow, Workday, AWS, Atlassian and most enterprise SaaS.'),
    protocol: 'Saml',
  },
  {
    id: 'wsfed',
    label: tk('WS-Federation relying party'),
    hint: tk('SharePoint, legacy .NET (WIF/OWIN) and ADFS-era applications.'),
    protocol: 'WsFederation',
  },
  {
    id: 'ldap',
    label: tk('LDAP application'),
    hint: tk('Legacy apps that bind and search over LDAP/LDAPS (read-only virtual directory).'),
    protocol: 'Ldap',
  },
  {
    id: 'radius',
    label: 'RADIUS (VPN / Wi-Fi / network)',
    hint: tk('VPN concentrators, firewalls, 802.1X controllers — PAP with TOTP.'),
    protocol: 'Radius',
  },
];

@Component({
  selector: 'nx-apps',
  imports: [FormsModule, AlertBox, WordsPipe, TranslatePipe],
  templateUrl: './apps-page.html',
  styleUrl: './apps-page.scss',
})
export class AppsPage implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);
  private readonly modules = inject(PlatformModules);
  /** Only protocols whose module runs here (Nexid:Modules): the server rejects the others. */
  protected readonly types = computed(() => TYPES.filter(t => this.modules.has(PROTOCOL_MODULES[t.protocol])));
  protected readonly protocolLabels = PROTOCOL_LABELS;
  protected readonly apps = signal<AppRow[]>([]);
  protected readonly creating = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly secret = signal<{ id: string; clientId: string; clientSecret: string } | null>(null);
  protected displayName = '';
  protected type = 'web';
  protected redirects = '';
  protected postLogout = '';
  protected allowRefreshTokens = true;
  protected allowDeviceFlow = false;

  protected selected(): NewAppType {
    const types = this.types();
    return types.find(t => t.id === this.type) ?? types[0] ?? TYPES[0];
  }

  async ngOnInit(): Promise<void> {
    await this.modules.load();
    if (!this.types().some(t => t.id === this.type)) this.type = this.types()[0]?.id ?? this.type;
    this.apps.set(await this.api.get<AppRow[]>(API.admin.apps));
  }

  protected open(id: string): void {
    void this.router.navigate(['/admin/apps', id]);
  }

  /** Two steps: the App Registry creates the application, then the protocol service registers its protocol identity. */
  protected async create(): Promise<void> {
    this.error.set(null);
    this.busy.set(true);
    const t = this.selected();
    try {
      const { id } = await this.api.post<{ id: string }>(API.admin.apps, {
        displayName: this.displayName,
        description: null,
        protocol: t.protocol,
      });
      if (t.kind) {
        const lines = (v: string) =>
          v
            .split(/\r?\n/)
            .map(s => s.trim())
            .filter(Boolean);
        const r = await this.api.post<{ clientId: string; clientSecret: string | null }>(API.admin.appOAuth(id), {
          kind: t.kind,
          redirectUris: t.kind === 'Machine' ? [] : lines(this.redirects),
          postLogoutRedirectUris: t.kind === 'Machine' ? [] : lines(this.postLogout),
          allowRefreshTokens: t.kind !== 'Machine' && this.allowRefreshTokens,
          allowDeviceFlow: t.kind === 'Native' && this.allowDeviceFlow,
        });
        if (r.clientSecret) this.secret.set({ id, clientId: r.clientId, clientSecret: r.clientSecret });
        else this.open(id);
      } else {
        this.open(id);
      }
      this.creating.set(false);
      this.displayName = '';
      await this.ngOnInit();
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
