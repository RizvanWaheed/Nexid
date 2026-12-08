/** One modality on the account page (GET /api/account/biometrics). */
export interface AccountBiometric {
  modality: string;
  /** Enabled by the organisation and running. */
  available: boolean;
  enrolled: boolean;
  enrolledAt: string | null;
  lastUsedAt: string | null;
  templates: number;
}
