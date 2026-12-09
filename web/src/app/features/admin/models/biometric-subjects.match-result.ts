/** Verification (1:1) or identification (1:N) answer of a modality service. */
export interface BiometricMatchResult {
  decision: 'Match' | 'NoMatch' | 'Rejected';
  score?: number | null;
  threshold: number;
  quality: number;
  liveness?: number | null;
  reasonCode?: string | null;
  reason?: string | null;
  candidates?: { subjectId: string; externalId: string; userId: string | null; score: number; position: string }[];
  gallerySize?: number;
}
