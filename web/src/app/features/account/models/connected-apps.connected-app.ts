/** An OpenID Connect application the user signed in to, with the scopes they granted it. */
export interface ConnectedApp {
  id: string;
  clientId: string;
  application: string;
  logoUrl: string | null;
  scopes: string[];
  grantedAt: string | null;
  thirdParty: boolean;
}
