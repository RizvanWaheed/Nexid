export interface Assignment {
  id: string;
  role: string;
  user: string | null;
  group: string | null;
  userId: string | null;
  groupId: string | null;
  source: string;
  expiresAt: string | null;
}
