import { CertificateView } from './certificate-view';

export interface IdpEndpoints {
  entityId: string;
  metadataUrl: string;
  singleSignOnUrl: string;
  singleLogoutUrl: string;
  spEntityId: string;
  acsUrl: string;
  signingCertificates: CertificateView[];
}
