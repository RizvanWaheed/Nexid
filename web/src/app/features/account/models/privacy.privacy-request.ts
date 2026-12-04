import { DsarType } from '../../../core/models';

export interface PrivacyRequest {
  id: string;
  type: DsarType;
  status: string;
  receivedAt: string;
  dueAt: string;
  completedAt: string | null;
  resolutionNotes: string | null;
  hasExport: boolean;
}
