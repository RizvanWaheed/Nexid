export interface MySession {
  id: string;
  createdAt: string;
  lastSeenAt: string;
  expiresAt: string;
  ipAddress: string | null;
  deviceLabel: string | null;
  authMethods: string[];
  persistent: boolean;
  current: boolean;
}
