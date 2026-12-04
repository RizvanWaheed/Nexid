using Nexid.Auth.Contracts;

namespace Nexid.AppRegistry.Application.Abstractions;

/// <summary>Port to the OAuth 2.0 service, used when the registry provisions a client itself (the onboarding Reference App).</summary>
public interface IOAuthRegistrarAbstractions
{
    Task<OAuthClientRegisteredContracts> RegisterAsync(RegisterOAuthClientRequestContracts request, CancellationToken ct);
}
