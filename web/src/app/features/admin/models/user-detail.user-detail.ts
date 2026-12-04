import { AdminRole } from '../../../core/models';

export interface UserDetail {
  id: string;
  userName: string;
  email: string | null;
  emailConfirmed: boolean;
  phoneNumber: string | null;
  displayName: string | null;
  givenName: string | null;
  familyName: string | null;
  department: string | null;
  jobTitle: string | null;
  status: string;
  source: string;
  externalId: string | null;
  adminRole: AdminRole;
  totpEnabled: boolean;
  createdAt: string;
  lastLoginAt: string | null;
  statusChangedAt: string | null;
  lockoutEnd: string | null;
  accessFailedCount: number;
  termsAcceptedAt: string | null;
  pseudonymized: boolean;
  hasPassword: boolean;
  manager: { id: string; userName: string; displayName: string | null } | null;
  groups: { groupId: string; name: string; source: string; expiresAt: string | null }[];
  passkeys: { id: string; nickname: string; createdAt: string; lastUsedAt: string | null }[];
  externalLogins: { loginProvider: string; providerDisplayName: string | null }[];
}
