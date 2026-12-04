export interface AdminSession {
  id: string;
  userId: string;
  user: string | null;
  email: string | null;
  createdAt: string;
  lastSeenAt: string;
  expiresAt: string;
  ipAddress: string | null;
  deviceLabel: string | null;
  userAgent: string | null;
  authMethods: string[];
  persistent: boolean;
  mfa: boolean;
  current: boolean;
}
