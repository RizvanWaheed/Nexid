namespace Nexid.Auth.Contracts;

public sealed record AuditCountsDtoContracts(int FailedWebhookDeliveries, int FailedLogins24h);
