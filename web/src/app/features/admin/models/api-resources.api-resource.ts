/** An API that access tokens can be issued for (RFC 8707 resource indicator), e.g. an MCP server. */
export interface ApiResource {
  id: string | null;
  identifier: string;
  name: string;
  description: string | null;
  scopes: string[];
  enabled: boolean;
  /** `admin`: defined here; `configuration`: by the installation; `nexid`: Nexid's own APIs (both read-only). */
  source: 'admin' | 'configuration' | 'nexid';
  applications: number;
  /** RFC 9728 metadata fields. */
  documentationUrl?: string | null;
  policyUrl?: string | null;
  termsUrl?: string | null;
  /** Where Nexid publishes the RFC 9728 document of this resource. */
  metadataUrl?: string | null;
  /** Granted to self-registered clients (RFC 7591, client ID metadata documents). */
  dynamicClients?: boolean;
}
