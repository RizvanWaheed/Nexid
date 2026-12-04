using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Messaging.Events;

public sealed record UserAdminRoleChangedEvents(Guid UserId, AdminRoleDomain Role) : IntegrationEventMessaging;
