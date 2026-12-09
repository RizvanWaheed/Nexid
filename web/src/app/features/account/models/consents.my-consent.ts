import { ConsentPurpose } from '../../../core/models';

/** The user's latest answer for one processing purpose. */
export interface MyConsent {
  purpose: ConsentPurpose;
  granted: boolean | null;
  recordedAt: string | null;
  upToDate: boolean;
}
