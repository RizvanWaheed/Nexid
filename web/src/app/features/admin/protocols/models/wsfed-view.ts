import { WsFedSettingsInput } from './wsfed-settings-input';

export interface WsFedView {
  id: string;
  applicationId: string;
  settings: WsFedSettingsInput;
  issuer: string;
  passiveEndpoint: string;
  metadataUrl: string;
  signingCertificateThumbprints: string[];
}
