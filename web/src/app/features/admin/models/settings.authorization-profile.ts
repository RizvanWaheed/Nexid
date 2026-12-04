/** Access-control profile of the organisation (owned by the authorization services). */
export interface AuthorizationProfile {
  enabledModels: string[];
  delivery: 'api' | 'token' | 'cache';
  content: string[];
  attributes: string[];
  includeInIdToken: boolean;
  allTokens: boolean;
  maxTokenBytes: number;
  cacheSeconds: number;
  version: number;
  updatedAt: string | null;
  warnings: string[];
}
