/** The organisation's biometric login policy (GET/PUT /api/admin/biometrics/policy). */
export interface BiometricPolicy {
  enabled: boolean;
  modalities: string[];
  allowPrimary: boolean;
  allowMfa: boolean;
  allowIdentify: boolean;
  identifyModalities: string[];
  identifyMargin: number;
  requireLiveness: boolean;
  allowSelfEnrollment: boolean;
  /** Read-only: modality services this installation runs. */
  deployedModalities?: string[];
  updatedAt?: string | null;
}
