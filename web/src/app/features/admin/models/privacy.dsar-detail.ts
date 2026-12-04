import { DsarStatus, DsarType } from '../../../core/models';

export interface DsarDetail {
  id: string;
  userId: string | null;
  subjectEmail: string;
  type: DsarType;
  status: DsarStatus;
  details: string | null;
  channel: string;
  receivedAt: string;
  dueAt: string;
  completedAt: string | null;
  resolutionNotes: string | null;
  hasExport: boolean;
  erasureInProgress: boolean;
  subject: { id: string; userName: string; displayName: string | null; status: string; pseudonymized: boolean } | null;
}
