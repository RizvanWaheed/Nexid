import { CertificateView } from './certificate-view';
import { IdpEndpoints } from './idp-endpoints';
import { SamlSpSettings } from './saml-sp-settings';

export interface SamlSpView {
  id: string;
  applicationId: string;
  settings: SamlSpSettings;
  certificates: CertificateView[];
  identityProvider: IdpEndpoints;
}
