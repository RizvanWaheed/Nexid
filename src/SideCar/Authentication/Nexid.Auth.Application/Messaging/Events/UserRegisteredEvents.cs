using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Messaging.Events;

public sealed record UserRegisteredEvents(Guid UserId, string? Email, IdentitySourceDomain Source) : IntegrationEventMessaging;
