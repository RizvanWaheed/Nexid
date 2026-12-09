/** A client that registered itself (RFC 7591) or is identified by its client ID metadata document. */
export interface RegisteredClient {
  applicationId: string;
  clientId: string;
  name: string | null;
  source: 'dynamic' | 'cimd';
  redirectUris: string[];
  softwareId: string | null;
  createdAt: string;
  lastUsedAt: string | null;
  expiresAt: string;
}
