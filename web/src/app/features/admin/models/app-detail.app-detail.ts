import { AppProtocol, ClaimMapping, MfaPolicyMode } from '../../../core/models';
import { AppRole } from './app-detail.app-role';

/** App Registry view of an application; protocol settings come from the protocol service. */
export interface AppDetail {
  id: string;
  displayName: string;
  description: string | null;
  logoUrl: string | null;
  protocol: AppProtocol;
  protocolKey: string | null;
  ownerUserId: string | null;
  mfaPolicy: MfaPolicyMode;
  mfaGroupIds: string[];
  allowedLoginMethods: string | number;
  requireAssignment: boolean;
  requireConsent?: boolean;
  privacyPolicyUrl?: string | null;
  termsUrl?: string | null;
  /** `admin`: added here; `dynamic`: registered itself (RFC 7591); `cimd`: client ID metadata document. */
  source?: 'admin' | 'dynamic' | 'cimd';
  claimMappings: ClaimMapping[];
  isReferenceApp: boolean;
  enabled: boolean;
  createdAt: string;
  roles: AppRole[];
}
