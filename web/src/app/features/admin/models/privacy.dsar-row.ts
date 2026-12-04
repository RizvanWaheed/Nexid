import { DsarStatus, DsarType } from '../../../core/models';

export interface DsarRow {
  id: string;
  userId: string | null;
  subjectEmail: string;
  type: DsarType;
  status: DsarStatus;
  channel: string;
  receivedAt: string;
  dueAt: string;
  completedAt: string | null;
  overdue: boolean;
  daysLeft: number;
}
