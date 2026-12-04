export interface Approval {
  id: string;
  justification: string;
  durationDays: number | null;
  createdAt: string;
  beneficiary: string;
  target: string;
}
