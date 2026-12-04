import { RadiusMfaMode } from './radius-mfa-mode';

export interface RadiusClientRow {
  id: string;
  name: string;
  address: string;
  requireMessageAuthenticator: boolean;
  mfaMode: RadiusMfaMode;
  sendRolesAsFilterId: boolean;
  enabled: boolean;
  createdAt: string;
}
