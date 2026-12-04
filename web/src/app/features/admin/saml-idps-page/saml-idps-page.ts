import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import { AlertBox } from '../../../shared/ui';
import { SamlIdp } from '../models/saml-idps.idp';
import { SamlIdpSettings } from '../models/saml-idps.settings';
import { IdpEndpointsCard } from '../protocols/idp-endpoints-card/idp-endpoints-card';
import { IdpEndpoints } from '../protocols/models/idp-endpoints';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { environment } from '../../../../environments/environment';

const BLANK: SamlIdpSettings = {
  displayName: '',
  entityId: '',
  singleSignOnUrl: '',
  singleSignOnBinding: 'Redirect',
  signingCertificates: [],
  signAuthnRequests: true,
  requireSignedAssertions: true,
  requestedNameIdFormat: 'Unspecified',
  attributeMap: null,
  autoProvision: false,
  autoLinkByEmail: false,
  defaultGroupId: null,
  showOnLoginPage: true,
  enabled: true,
  clockSkewSeconds: 120,
};

/** Enterprise SAML identity providers users can sign in with (Nexid as SAML service provider), and Nexid's own SAML keys. */
@Component({
  selector: 'nx-saml-idps',
  imports: [FormsModule, AlertBox, IdpEndpointsCard, TranslatePipe, NxDatePipe],
  templateUrl: './saml-idps-page.html',
  styleUrl: './saml-idps-page.scss',
})
export class SamlIdpsPage implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly idps = signal<SamlIdp[]>([]);
  protected readonly endpoints = signal<IdpEndpoints | null>(null);
  protected readonly editing = signal(false);
  protected readonly editId = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected form: SamlIdpSettings = { ...BLANK };
  protected certs = '';
  protected metadataUrl = '';
  protected metadataXml = '';

  async ngOnInit(): Promise<void> {
    const [idps, endpoints] = await Promise.all([
      this.api.get<SamlIdp[]>(API.admin.samlIdentityProviders),
      this.api.get<IdpEndpoints>(API.admin.samlEndpoints),
    ]);
    this.idps.set(idps);
    this.endpoints.set(endpoints);
  }

  protected startNew(): void {
    this.editId.set(null);
    this.form = { ...BLANK };
    this.certs = '';
    this.editing.set(true);
  }

  protected edit(p: SamlIdp): void {
    this.editId.set(p.id);
    this.form = { ...p.settings };
    this.certs = p.settings.signingCertificates.join('\n');
    this.editing.set(true);
  }

  protected async importMetadata(): Promise<void> {
    await this.run(
      async () => {
        const s = await this.api.post<SamlIdpSettings>(API.admin.samlIdentityProviderMetadata, {
          url: this.metadataUrl || null,
          xml: this.metadataXml || null,
        });
        this.form = { ...s, displayName: this.form.displayName || s.displayName };
        this.certs = s.signingCertificates.join('\n');
      },
      tk('Metadata imported — review and save.'),
      false,
    );
  }

  protected async save(): Promise<void> {
    const pem =
      this.certs.match(/-----BEGIN CERTIFICATE-----[\s\S]+?-----END CERTIFICATE-----/g) ??
      (this.certs.trim() ? [this.certs.trim()] : []);
    const body = { ...this.form, signingCertificates: pem };
    const id = this.editId();
    await this.run(async () => {
      if (id) await this.api.put(API.admin.samlIdentityProvider(id), body);
      else await this.api.post(API.admin.samlIdentityProviders, body);
      this.editing.set(false);
    }, tk('Identity provider saved.'));
  }

  protected async remove(id: string): Promise<void> {
    if (!confirm(t('Delete this identity provider? Linked accounts can no longer sign in with it.'))) return;
    await this.run(() => this.api.delete(API.admin.samlIdentityProvider(id)), tk('Identity provider deleted.'));
  }

  protected async rotateKey(): Promise<void> {
    if (
      !confirm(
        t('Rotate the SAML signing key? Partners that pin the certificate (no metadata refresh) must be updated.'),
      )
    )
      return;
    await this.run(() => this.api.post(API.admin.samlSigningKeyRotate), tk('Signing key rotated.'));
  }

  private async run(action: () => Promise<unknown>, success: string, reload = true): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      if (reload) await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
