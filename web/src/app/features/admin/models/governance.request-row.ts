import { AccessRequestStatus } from '../../../core/models';

export interface RequestRow {
  id: string;
  status: AccessRequestStatus;
  justification: string;
  durationDays: number | null;
  createdAt: string;
  decidedAt: string | null;
  decisionComment: string | null;
  beneficiary: { id: string; userName: string; displayName: string | null; department: string | null };
  target: string;
  privileged: boolean;
}
