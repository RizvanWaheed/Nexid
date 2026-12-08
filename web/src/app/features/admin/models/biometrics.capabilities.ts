/** What a modality service accepts (GET /api/admin/biometrics/{modality}/capabilities). */
export interface BiometricCapabilities {
  slug: string;
  enabled: boolean;
  available: boolean;
  algorithm: string | null;
  threshold: number | null;
  minFrames: number;
  maxFrames: number;
  livenessAvailable: boolean;
  livenessRequiredForMatching: boolean;
  requiresPosition: boolean;
  allowedPositions: string[];
  minQuality: number;
}
