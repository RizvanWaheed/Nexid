namespace Nexid.Auth.Messaging.Events;

/// <summary>Tenant created or its settings changed; services drop cached tenant snapshots.</summary>
public sealed record TenantChangedEvents(Guid ChangedTenantId) : IntegrationEventMessaging;
