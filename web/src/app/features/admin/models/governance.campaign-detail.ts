export interface CampaignDetail {
  id: string;
  name: string;
  status: string;
  dueAt: string;
  items: {
    id: string;
    entitlementLabel: string;
    decision: string;
    comment: string | null;
    user: {
      id: string;
      userName: string;
      displayName: string | null;
      department: string | null;
      status: string;
      lastLoginAt: string | null;
    };
  }[];
}
