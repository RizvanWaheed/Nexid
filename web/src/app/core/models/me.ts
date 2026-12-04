import { AdminRole } from './admin-role';
import { IdentitySource } from './identity-source';
import { Branding } from './branding';

export interface Me {
  id: string;
  userName: string;
  email: string | null;
  emailConfirmed: boolean;
  phoneNumber: string | null;
  displayName: string;
  givenName: string | null;
  familyName: string | null;
  locale: string | null;
  department: string | null;
  jobTitle: string | null;
  source: IdentitySource;
  adminRole: AdminRole;
  createdAt: string;
  lastLoginAt: string | null;
  amr: string[];
  tenant: {
    id: string;
    slug: string;
    name: string;
    plan: string;
    branding: Branding;
    children: { id: string; slug: string; name: string }[];
    localization?: { defaultLocale: string; supportedLocales: string[] };
  };
}
