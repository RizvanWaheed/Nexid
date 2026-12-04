using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Nexid.Authz.Client;

/// <summary>
/// Obtains an <c>authz.check</c> access token from Nexid with the client-credentials grant and refreshes it a minute
/// before it expires (one token per application). Used when <see cref="AuthzClientOptions.ClientId"/> is set.
/// </summary>
public sealed class ClientCredentialsTokenProvider(IHttpClientFactory factory, IOptions<AuthzClientOptions> options, TimeProvider time)
{
    public const string TokenClient = "nexid-authz-token";

    private readonly SemaphoreSlim gate = new(1, 1);
    private string? token;
    private DateTimeOffset expires;

    public async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (token is not null && time.GetUtcNow() < expires) return token;
        await gate.WaitAsync(ct);
        try
        {
            if (token is not null && time.GetUtcNow() < expires) return token;
            var o = options.Value;
            if (o.TokenEndpoint is null || o.ClientId is null) throw new InvalidOperationException("NexidAuthz:TokenEndpoint and ClientId are required.");
            using var response = await factory.CreateClient(TokenClient).PostAsync(o.TokenEndpoint, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = o.ClientId,
                ["client_secret"] = o.ClientSecret ?? "",
                ["scope"] = o.Scope,
            }), ct);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<TokenResponse>(ct) ?? throw new InvalidOperationException("Empty token response.");
            token = body.AccessToken;
            expires = time.GetUtcNow().AddSeconds(Math.Max(30, body.ExpiresIn - 60));
            return token;
        }
        finally
        {
            gate.Release();
        }
    }

    private sealed record TokenResponse([property: JsonPropertyName("access_token")] string AccessToken, [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
