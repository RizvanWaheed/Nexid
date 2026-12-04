import { SamlAttributeMap } from './saml-idps.attribute-map';

export interface SamlIdpSettings {
  displayName: string;
  entityId: string;
  singleSignOnUrl: string;
  singleSignOnBinding: 'Redirect' | 'Post';
  signingCertificates: string[];
  signAuthnRequests: boolean;
  requireSignedAssertions: boolean;
  requestedNameIdFormat: 'Unspecified' | 'EmailAddress' | 'Persistent' | 'Transient';
  attributeMap: SamlAttributeMap | null;
  autoProvision: boolean;
  autoLinkByEmail: boolean;
  defaultGroupId: string | null;
  showOnLoginPage: boolean;
  enabled: boolean;
  clockSkewSeconds: number;
}
