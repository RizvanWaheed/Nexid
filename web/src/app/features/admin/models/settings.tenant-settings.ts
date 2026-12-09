import { Branding } from '../../../core/models';
import { PasswordPolicy } from './settings.password-policy';
import { SessionPolicy } from './settings.session-policy';
import { RegistrationPolicy } from './settings.registration-policy';
import { License } from './settings.license';
import { LocalizationPolicy } from './settings.localization-policy';
import { SignInMethods } from './settings.sign-in-methods';

export interface TenantSettings {
  id: string;
  slug: string;
  name: string;
  plan: string;
  createdAt: string;
  parent: { id: string; slug: string; name: string } | null;
  branding: Branding;
  passwordPolicy: PasswordPolicy;
  sessionPolicy: SessionPolicy;
  registration: RegistrationPolicy;
  license: License;
  localization: LocalizationPolicy;
  signInMethods?: SignInMethods;
}
