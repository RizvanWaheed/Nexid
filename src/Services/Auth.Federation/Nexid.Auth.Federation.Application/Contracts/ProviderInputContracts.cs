using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Federation.Application.Contracts;

public sealed record ProviderInputContracts(ExternalProviderKindDomain Kind, string DisplayName, string ClientId, string? ClientSecret, string? Scopes, string? Authority,
    string? AppleTeamId, string? AppleKeyId, string? ApplePrivateKey, bool Enabled, bool AutoProvision, bool AutoLinkByVerifiedEmail, Guid? DefaultGroupId);
