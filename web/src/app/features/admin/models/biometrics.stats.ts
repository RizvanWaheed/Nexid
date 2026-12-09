/** Template and operation counts of a modality (GET /api/admin/biometrics/{modality}/stats). */
export interface BiometricStats {
  templates: number;
  subjects: number;
  enrollments: number;
  verifications: number;
  matches: number;
  rejections: number;
  identifications: number;
  since: string;
}
