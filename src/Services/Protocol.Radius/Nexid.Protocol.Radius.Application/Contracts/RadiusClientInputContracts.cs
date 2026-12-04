using Nexid.Protocol.Radius.Domain;

namespace Nexid.Protocol.Radius.Application.Contracts;

/// <param name="SharedSecret">On create: null generates one. On update: null keeps the current secret.</param>
public sealed record RadiusClientInputContracts(string Name, string Address, string? SharedSecret, bool RequireMessageAuthenticator, RadiusMfaMode MfaMode,
    bool SendRolesAsFilterId, bool Enabled);
