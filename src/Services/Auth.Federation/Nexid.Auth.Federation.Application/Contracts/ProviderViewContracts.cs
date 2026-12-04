using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Federation.Application.Contracts;

public sealed record ProviderViewContracts(Guid Id, ExternalProviderKindDomain Kind, string DisplayName, string ClientId, string? Scopes, string? Authority, string? AppleTeamId,
    string? AppleKeyId, bool Enabled, bool AutoProvision, bool AutoLinkByVerifiedEmail, Guid? DefaultGroupId, DateTimeOffset CreatedAt, bool HasSecret,
    bool HasAppleKey, int LinkedUsers);
