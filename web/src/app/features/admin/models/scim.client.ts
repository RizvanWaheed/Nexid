export interface ScimClientRow {
  id: string;
  name: string;
  tokenHint: string;
  enabled: boolean;
  createdAt: string;
  expiresAt: string | null;
  lastUsedAt: string | null;
  baseUrl: string;
}
