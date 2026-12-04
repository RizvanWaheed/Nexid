export interface Session {
  id: string;
  deviceLabel: string;
  ipAddress: string;
  lastSeenAt: string;
  authMethods: string[];
}
