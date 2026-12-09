/** A biometric subject (person) of the organisation. */
export interface BiometricSubject {
  id: string;
  externalId: string;
  displayName: string | null;
  userId: string | null;
  status: 'Active' | 'Suspended';
  createdAt: string;
  updatedAt: string;
}
