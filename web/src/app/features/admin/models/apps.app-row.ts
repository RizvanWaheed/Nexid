import { AppProtocol, MfaPolicyMode } from '../../../core/models';

export interface AppRow {
  id: string;
  displayName: string;
  protocol: AppProtocol;
  protocolKey: string | null;
  mfaPolicy: MfaPolicyMode;
  allowedLoginMethods: string | number;
  requireAssignment: boolean;
  enabled: boolean;
  isReferenceApp: boolean;
  createdAt: string;
}
