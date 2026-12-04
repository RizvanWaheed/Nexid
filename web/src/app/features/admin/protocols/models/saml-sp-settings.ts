import { AcsEndpoint } from './acs-endpoint';
import { NameIdFormat } from './name-id-format';
import { AttributeProfile } from './attribute-profile';

export interface SamlSpSettings {
  entityId: string;
  assertionConsumerServices: AcsEndpoint[];
  singleLogoutUrl: string | null;
  singleLogoutBinding: 'Post' | 'Redirect';
  signingCertificates: string[];
  encryptionCertificate: string | null;
  requireSignedRequests: boolean;
  signResponse: boolean;
  signAssertion: boolean;
  encryptAssertion: boolean;
  nameIdFormat: NameIdFormat;
  nameIdClaim: string | null;
  attributeProfile: AttributeProfile;
  assertionLifetimeMinutes: number;
  allowIdpInitiated: boolean;
  defaultRelayState: string | null;
}
