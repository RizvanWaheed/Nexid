import { EnvironmentExamples } from './environment-examples';

/** Placeholder examples shared by every build configuration. */
export const EXAMPLE_VALUES: EnvironmentExamples = {
  redirectUri: 'https://app.example.com/signin-oidc',
  postLogoutRedirectUri: 'https://app.example.com/',
  logoUrl: 'https://…',
  samlSpMetadataUrl: 'https://sp.example.com/saml/metadata',
  wsfedReplyUrl: 'https://portal.example.com/_trust/',
  oidcIssuerUrl: 'https://idp.example.com/realms/corp',
  samlIdpMetadataUrl: 'https://idp.example.com/FederationMetadata.xml',
  siemCollectorUrl: 'https://siem.example.com/collector',
};
