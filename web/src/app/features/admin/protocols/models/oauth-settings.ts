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
}
