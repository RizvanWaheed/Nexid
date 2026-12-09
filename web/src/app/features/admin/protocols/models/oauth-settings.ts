import { ApplicationKind } from '../../../../core/models';
import { AuthorizationScope } from './authorization-scope';

export interface OAuthSettings {
  clientId: string;
  kind: ApplicationKind;
  clientType: string;
  redirectUris: string[];
  postLogoutRedirectUris: string[];
  allowRefreshTokens: boolean;
  allowDeviceFlow: boolean;
  /** Scopes of the authorization services this client may request (audience nexid-authz). */
  authorizationScopes?: AuthorizationScope[];
  /** API resources (RFC 8707 identifiers) this client may request tokens for. */
  resources?: string[] | null;
  /** RFC 8693 token exchange (confidential clients). */
  tokenExchange?: boolean;
  tokenExchangeMode?: 'delegation' | 'impersonation';
  /** API resources this client serves: tokens issued for them are the ones it may exchange. */
  servedResources?: string[] | null;
  /** OpenID Connect CIBA: the client may ask users for approval out of band (confidential clients). */
  ciba?: boolean;
  cibaDeliveryMode?: 'poll' | 'ping';
  cibaNotificationEndpoint?: string | null;
  /** Requests must carry the user's own code (user_code). */
  cibaUserCode?: boolean;
}
