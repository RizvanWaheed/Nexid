import { CertificateView } from '../protocols/models/certificate-view';
import { SamlIdpSettings } from './saml-idps.settings';

export interface SamlIdp {
  id: string;
  settings: SamlIdpSettings;
  certificates: CertificateView[];
  spEntityId: string;
  acsUrl: string;
  spMetadataUrl: string;
  createdAt: string;
}
