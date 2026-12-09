import { BiometricLogin } from './biometric-login';
import { Branding } from './branding';
import { LoginProvider } from './login-provider';

export interface AuthContext {
  tenant: { id: string; slug: string; name: string };
  branding: Branding;
  methods: {
    password: boolean;
    passkey: boolean;
    ldap: boolean;
    kerberos: boolean;
    providers: LoginProvider[];
    /** Absent or null when biometric sign-in is not offered. */
    biometric?: BiometricLogin | null;
    /** Passwordless e-mail sign-in (magic link and/or one-time code); absent or null when not offered. */
    email?: { magicLink: boolean; code: boolean } | null;
    /** E-mail domains are routed to identity providers: ask for the address first. */
    domainRouting?: boolean;
  };
  selfRegistration: boolean;
  passwordPolicy: {
    minLength: number;
    requireUppercase: boolean;
    requireLowercase: boolean;
    requireDigit: boolean;
    requireSymbol: boolean;
    hibpEnabled: boolean;
  };
  application: { displayName: string; logoUrl?: string | null; mfaRequired: boolean } | null;
  authenticated: boolean;
  /** Languages offered by the tenant (supportedLocales is never empty). */
  localization?: { defaultLocale: string; supportedLocales: string[] };
}
