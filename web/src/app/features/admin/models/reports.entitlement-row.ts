export interface EntitlementRow {
  userId: string;
  userName: string;
  application: string;
  role: string;
  grantedVia: string;
  source: string;
  grantedAt: string;
  expiresAt: string | null;
  privileged: boolean;
}
