export interface Entitlement {
  name: string;
  kind: string;
  applicationName: string | null;
  source: string;
  grantedAt: string;
  expiresAt: string | null;
  viaGroup: boolean;
}
