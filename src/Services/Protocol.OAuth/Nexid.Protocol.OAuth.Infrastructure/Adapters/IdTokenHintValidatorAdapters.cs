using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nexid.Protocol.OAuth.Application.Abstractions;
using OpenIddict.Server;

namespace Nexid.Protocol.OAuth.Infrastructure.Adapters;

/// <summary>
/// Checks an <c>id_token_hint</c>: signed with one of this server's signing keys, issued by this server, for the client
/// that sends it. It may have expired (an ID token hints at who the user is, it does not authenticate them).
/// </summary>
public sealed class IdTokenHintValidatorAdapters(IOptionsMonitor<OpenIddictServerOptions> server) : IIdTokenHintValidatorAbstractions
{
    private static readonly JsonWebTokenHandler Handler = new() { MapInboundClaims = false };

    public async Task<string?> SubjectAsync(string idToken, string clientId, CancellationToken ct)
    {
        if (idToken.Length > 16_384) return null;
        var options = server.CurrentValue;
        var parameters = new TokenValidationParameters
        {
            ValidIssuer = options.Issuer?.AbsoluteUri,
            ValidateIssuer = options.Issuer is not null,
            ValidAudience = clientId,
            ValidateAudience = true,
            ValidateLifetime = false,
            IssuerSigningKeys = options.SigningCredentials.Select(c => c.Key).ToList(),
            ValidTypes = ["JWT"],
        };
        var result = await Handler.ValidateTokenAsync(idToken, parameters);
        return result.IsValid && result.Claims.TryGetValue("sub", out var sub) ? sub as string : null;
    }
}
