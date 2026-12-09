using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;

/// <summary>GET <c>/api/auth/external/{providerId:guid}</c>: Start sign-in with an identity provider.</summary>
public sealed record StartCommandExternalLogins(Guid ProviderId, string? ReturnUrl, string? Mode, string? LoginHint = null) : ICommandCqrs<ExternalLoginStartExternalLogins>;
