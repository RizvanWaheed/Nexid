import { BiometricTemplate } from './biometric-subjects.template';

/** One modality's templates of a subject (fan-out of GET /api/admin/biometrics/subjects/{id}/templates). */
export interface ModalityTemplates {
  modality: string;
  service: string;
  available: boolean;
  templates: BiometricTemplate[] | null;
}
