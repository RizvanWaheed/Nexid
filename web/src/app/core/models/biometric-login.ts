/** Biometric sign-in offered by the tenant (auth context), when the biometric module runs and the policy allows it. */
export interface BiometricLogin {
  /** Modalities usable to sign in (slugs: face, fingerprint, iris…). */
  modalities: string[];
  /** Login + biometric (1:1). */
  verify: boolean;
  /** Biometric alone (1:N search), with these modalities. */
  identify: boolean;
  identifyModalities: string[];
}
