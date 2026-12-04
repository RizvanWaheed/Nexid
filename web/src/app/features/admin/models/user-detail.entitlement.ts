export interface Entitlement {
  roleAssignmentId: string | null;
  name: string;
  kind: string;
  applicationName: string | null;
  source: string;
  expiresAt: string | null;
  viaGroup: boolean;
}
