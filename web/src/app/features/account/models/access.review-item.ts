export interface ReviewItem {
  id: string;
  entitlementLabel: string;
  decision: string;
  campaign: string;
  dueAt: string;
  user: { userName: string; displayName: string | null; department: string | null; lastLoginAt: string | null };
}
