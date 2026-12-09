/** An e-mail domain routed to one of the organisation's identity providers (home-realm discovery). */
export interface DomainRoute {
  id: string;
  domain: string;
  includeSubdomains: boolean;
  providerKind: 'oidc' | 'saml';
  providerId: string;
  providerName: string;
  forceSso: boolean;
  verifiedAt: string | null;
  lastCheckedAt: string | null;
  /** DNS name and value of the TXT record that proves ownership. */
  recordName: string;
  recordValue: string;
  active: boolean;
}
