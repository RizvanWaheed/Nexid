export type ConsentLegalBasis =
  | 'Consent'
  | 'Contract'
  | 'LegalObligation'
  | 'VitalInterests'
  | 'PublicTask'
  | 'LegitimateInterests';

/** A processing purpose of the organisation (Privacy service). */
export interface ConsentPurpose {
  id: string;
  key: string;
  name: string;
  description: string;
  legalBasis: ConsentLegalBasis;
  version: number;
  askAtSignIn: boolean;
  active: boolean;
  updatedAt: string;
}
