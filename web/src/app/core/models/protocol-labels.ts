import { AppProtocol } from './app-protocol';

export const PROTOCOL_LABELS: Record<AppProtocol, string> = {
  Oidc: 'OpenID Connect',
  OAuth: 'OAuth 2.0 (machine)',
  Saml: 'SAML 2.0',
  WsFederation: 'WS-Federation',
  Radius: 'RADIUS',
  Ldap: 'LDAP',
};
