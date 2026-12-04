import { AdminRole, UserStatus } from '../../../core/models';

export interface UserRow {
  id: string;
  userName: string;
  email: string | null;
  displayName: string | null;
  department: string | null;
  status: UserStatus;
  source: string;
  adminRole: AdminRole;
  lastLoginAt: string | null;
  mfa: boolean;
  locked: boolean;
}
