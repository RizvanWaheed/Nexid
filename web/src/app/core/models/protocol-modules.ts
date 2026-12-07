import { AppProtocol } from './app-protocol';

/** The module that serves each sign-in protocol: an application of that protocol needs it deployed. */
export const PROTOCOL_MODULES: Record<AppProtocol, string> = {
  Oidc: 'oidc',
  OAuth: 'oauth',
  Saml: 'saml',
  WsFederation: 'wsfed',
  Radius: 'radius',
  Ldap: 'ldapserver',
};
