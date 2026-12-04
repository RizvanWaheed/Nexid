export interface PasswordPolicy {
  minLength: number;
  requireUppercase: boolean;
  requireLowercase: boolean;
  requireDigit: boolean;
  requireSymbol: boolean;
  hibpEnabled: boolean;
  hibpMinBreachCount: number;
  maxFailedAttempts: number;
  lockoutMinutes: number;
}
