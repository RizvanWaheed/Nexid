export interface UserRow {
  id: string;
  userName: string;
  email: string | null;
  displayName: string | null;
  status: string;
  source: string;
  adminRole: string;
  mfaEnrolled: boolean;
  lastLoginAt: string | null;
  createdAt: string;
}
