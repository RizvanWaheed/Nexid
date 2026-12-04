export interface Campaign {
  id: string;
  name: string;
  reviewer: string | null;
  dueAt: string;
  status: string;
  total: number;
  decided: number;
  revoked: number;
  revokeUndecided: boolean;
  createdAt: string;
}
