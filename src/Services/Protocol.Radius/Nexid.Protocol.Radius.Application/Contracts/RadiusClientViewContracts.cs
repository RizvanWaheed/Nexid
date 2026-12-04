using Nexid.Protocol.Radius.Domain;

namespace Nexid.Protocol.Radius.Application.Contracts;

public sealed record RadiusClientViewContracts(Guid Id, string Name, string Address, bool RequireMessageAuthenticator, RadiusMfaMode MfaMode, bool SendRolesAsFilterId,
    bool Enabled, DateTimeOffset CreatedAt);
