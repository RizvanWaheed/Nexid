export interface RegistrationPolicy {
  selfRegistrationEnabled: boolean;
  requireEmailConfirmation: boolean;
  allowedEmailDomains: string[];
  privacyPolicyVersion: string | null;
}
