export interface MyRequest {
  id: string;
  status: string;
  justification: string;
  durationDays: number | null;
  createdAt: string;
  decidedAt: string | null;
  decisionComment: string | null;
  target: string;
}
