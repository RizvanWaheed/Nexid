export interface WsFedSettingsInput {
  realm: string;
  replyUrls: string[];
  tokenType: 'Saml11' | 'Saml20';
  nameIdClaim: string;
  tokenLifetimeMinutes: number;
}
