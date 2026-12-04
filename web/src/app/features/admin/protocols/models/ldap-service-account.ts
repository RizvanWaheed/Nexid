export interface LdapServiceAccount {
  id: string;
  name: string;
  bindDn: string;
  enabled: boolean;
  createdAt: string;
  lastUsedAt: string | null;
}
