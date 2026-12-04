export interface Security {
  hasPassword: boolean;
  directoryManaged: boolean;
  totpEnabled: boolean;
  recoveryCodesLeft: number;
  passkeys: {
    id: string;
    nickname: string;
    createdAt: string;
    lastUsedAt: string | null;
    isBackedUp: boolean;
    isBackupEligible: boolean;
    transports: string[];
  }[];
  externalLogins: { id: string; providerId: string; provider: string; email: string | null }[];
  availableProviders: { id: string; displayName: string; kind: string }[];
}
