/** Client registration rules of an organisation (RFC 7591, client ID metadata documents). */
export interface RegistrationPolicy {
  /** `off`: no registration; `token`: an initial access token is required; `open`: anyone may register. */
  mode: 'off' | 'token' | 'open';
  clientMetadataDocuments: boolean;
  /** Hosts whose metadata documents are accepted (subdomains included); empty: any public https host. */
  trustedClientDomains: string[];
  unusedClientDays: number;
  /** Installation switches (`Nexid:OAuth:Registration`), read-only here. */
  installationEnabled: boolean;
  installationMetadataDocuments: boolean;
  /** This organisation receives registrations that name no organisation. */
  isDefaultTenant: boolean;
  registrationEndpoint: string;
}
