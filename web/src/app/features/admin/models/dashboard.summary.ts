export interface Summary {
  totalUsers: number;
  activeUsers: number;
  suspendedUsers: number;
  deprovisionedUsers: number;
  mfaEnrolledActiveUsers: number;
  mfaCoveragePercent: number;
  passkeyUsers: number;
  privilegedUsers: number;
  inactiveUsers90Days: number;
  activeSessions: number;
  applications: number;
  appsRequiringMfa: number;
  pendingAccessRequests: number;
  openReviewCampaigns: number;
  openDataSubjectRequests: number;
  overdueDataSubjectRequests: number;
  failedWebhookDeliveries: number;
  failedLogins24h: number;
}
