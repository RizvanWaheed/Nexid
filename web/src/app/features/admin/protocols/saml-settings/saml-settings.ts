import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../../core/api';
import { problemMessage } from '../../../../core/problem-message';
import { AuthStore } from '../../../../core/auth.store';
import { AlertBox } from '../../../../shared/ui';
import { IdpEndpointsCard } from '../idp-endpoints-card/idp-endpoints-card';
import { IdpEndpoints } from '../models/idp-endpoints';
import { SamlSpSettings } from '../models/saml-sp-settings';
import { SamlSpView } from '../models/saml-sp-view';
import { isNotFound } from '../is-not-found';
import { lines } from '../lines';
import { TranslatePipe, tk } from '../../../../core/i18n';
import { API } from '../../../../core/api-endpoints';
import { environment } from '../../../../../environments/environment';

const BLANK: SamlSpSettings = {
  entityId: '',
  assertionConsumerServices: [],
  singleLogoutUrl: null,
  singleLogoutBinding: 'Redirect',
  signingCertificates: [],
  encryptionCertificate: null,
  requireSignedRequests: false,
  signResponse: true,
  signAssertion: true,
  encryptAssertion: false,
  nameIdFormat: 'EmailAddress',
  nameIdClaim: null,
  attributeProfile: 'Basic',
  assertionLifetimeMinutes: 5,
  allowIdpInitiated: false,
  defaultRelayState: null,
};

/** SAML 2.0 service provider settings (SAML service). */
@Component({
  selector: 'nx-saml-settings',
  imports: [FormsModule, AlertBox, IdpEndpointsCard, TranslatePipe],
  templateUrl: './saml-settings.html',
  styleUrl: './saml-settings.scss',
})
export class SamlSettings implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  readonly appId = input.required<string>();
  readonly changed = output<void>();
  protected readonly view = signal<SamlSpView | null>(null);
  protected readonly idp = signal<IdpEndpoints | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form: SamlSpSettings = { ...BLANK };
  protected acs = '';
  protected signing = '';
  protected encryption = '';
  protected metadataUrl = '';
  protected metadataXml = '';

  async ngOnInit(): Promise<void> {
    this.idp.set(await this.api.get<IdpEndpoints>(API.admin.samlEndpoints));
    await this.load();
  }

  private url(path = ''): string {
    return API.admin.appSaml(this.appId(), path);
  }

  private async load(): Promise<void> {
    try {
      const v = await this.api.get<SamlSpView>(this.url());
      this.view.set(v);
      this.apply(v.settings);
    } catch (err) {
      if (!isNotFound(err)) this.fail(err);
    }
  }

  private apply(s: SamlSpSettings): void {
    this.form = { ...s };
    this.acs = [...s.assertionConsumerServices]
      .sort((a, b) => Number(b.isDefault) - Number(a.isDefault) || a.index - b.index)
      .map(a => a.url)
      .join('\n');
    this.signing = s.signingCertificates.join('\n');
    this.encryption = s.encryptionCertificate ?? '';
  }

  protected async importMetadata(): Promise<void> {
    this.message.set(null);
    try {
      this.apply(
        await this.api.post<SamlSpSettings>(this.url('/metadata'), {
          url: this.metadataUrl || null,
          xml: this.metadataXml || null,
        }),
      );
      this.ok.set(true);
      this.message.set(tk('Metadata imported — review and save.'));
    } catch (err) {
      this.fail(err);
    }
  }

  protected async save(): Promise<void> {
    this.message.set(null);
    const pem = (v: string) =>
      v.match(/-----BEGIN CERTIFICATE-----[\s\S]+?-----END CERTIFICATE-----/g) ?? (v.trim() ? [v.trim()] : []);
    try {
      const v = await this.api.put<SamlSpView>(this.url(), {
        ...this.form,
        singleLogoutUrl: this.form.singleLogoutUrl || null,
        defaultRelayState: this.form.defaultRelayState || null,
        assertionConsumerServices: lines(this.acs).map((url, index) => ({
          url,
          index,
          isDefault: index === 0,
          binding: 'Post',
        })),
        signingCertificates: pem(this.signing),
        encryptionCertificate: pem(this.encryption)[0] ?? null,
      });
      this.view.set(v);
      this.apply(v.settings);
      this.ok.set(true);
      this.message.set(tk('SAML settings saved.'));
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
