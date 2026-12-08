import { BiometricSubject } from './biometric-subjects.subject';

export interface BiometricSubjectPage {
  items: BiometricSubject[];
  total: number;
  skip: number;
  take: number;
}
