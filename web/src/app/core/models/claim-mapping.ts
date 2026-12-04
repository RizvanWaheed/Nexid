import { ClaimSource } from './claim-source';

export interface ClaimMapping {
  claimType: string;
  source: ClaimSource;
  value?: string | null;
  requiredScope?: string | null;
  includeInIdToken: boolean;
  includeInAccessToken: boolean;
}
