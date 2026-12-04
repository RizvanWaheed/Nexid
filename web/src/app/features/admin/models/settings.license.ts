export interface License {
  plan: string;
  activeIdentities: number;
  maxActiveIdentities: number | null;
  childTenants: number;
  maxChildTenants: number | null;
  limits: { ldapConnectors: boolean; federationConnectors: boolean; siemWebhooks: boolean };
}
