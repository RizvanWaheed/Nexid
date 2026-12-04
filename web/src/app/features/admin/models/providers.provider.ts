import { ProviderKind } from '../../../core/models';

export interface Provider {
  id: string;
  kind: ProviderKind;
  displayName: string;
  clientId: string;
  scopes: string | null;
  authority: string | null;
  appleTeamId: string | null;
  appleKeyId: string | null;
  enabled: boolean;
  autoProvision: boolean;
  autoLinkByVerifiedEmail: boolean;
  defaultGroupId: string | null;
  hasSecret: boolean;
  hasAppleKey: boolean;
  linkedUsers: number;
}
