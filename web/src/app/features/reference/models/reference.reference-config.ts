export interface ReferenceConfig {
  tenant: string;
  clientId: string;
  authority: string;
  redirectUri: string;
  postLogoutRedirectUri: string;
  scopes: string;
}
