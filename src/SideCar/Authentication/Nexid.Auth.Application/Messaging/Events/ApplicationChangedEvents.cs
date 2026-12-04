namespace Nexid.Auth.Messaging.Events;

/// <summary>OIDC client created/updated; the Directory keeps a projection for entitlements and approvals.</summary>
public sealed record ApplicationChangedEvents(Guid ApplicationId, string DisplayName, Guid? OwnerUserId, bool Enabled) : IntegrationEventMessaging;
