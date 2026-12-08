/** Template metadata (never the template itself). */
export interface BiometricTemplate {
  id: string;
  position: string;
  source: string;
  algorithm: string;
  qualityScore: number;
  createdAt: string;
}
