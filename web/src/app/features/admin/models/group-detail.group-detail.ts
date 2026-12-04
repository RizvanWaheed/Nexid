export interface GroupDetail {
  id: string;
  name: string;
  description: string | null;
  source: string;
  externalId: string | null;
  requestable: boolean;
  ownerUserId: string | null;
  members: {
    userId: string;
    userName: string;
    displayName: string | null;
    status: string;
    source: string;
    addedAt: string;
    expiresAt: string | null;
  }[];
  roles: { id: string; appRoleId: string; role: string; application: string }[];
}
