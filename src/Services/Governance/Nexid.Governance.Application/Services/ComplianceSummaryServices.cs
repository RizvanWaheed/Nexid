namespace Nexid.Governance.Application.Services;

public sealed record ComplianceSummaryServices(
    int TotalUsers,
    int ActiveUsers,
    int SuspendedUsers,
    int DeprovisionedUsers,
    int MfaEnrolledActiveUsers,
    double MfaCoveragePercent,
    int PasskeyUsers,
    int PrivilegedUsers,
    int InactiveUsers90Days,
    int ActiveSessions,
    int Applications,
    int AppsRequiringMfa,
    int PendingAccessRequests,
    int OpenReviewCampaigns,
    int OpenDataSubjectRequests,
    int OverdueDataSubjectRequests,
    int FailedWebhookDeliveries,
    int FailedLogins24h);
