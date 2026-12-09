using Nexid.Auth.Security;
using System.Buffers.Text;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Persistence;
using Nexid.Auth.Federation.Application.Services;
using Nexid.Auth.Federation.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Infrastructure.Services;

/// <summary>
/// Configuration-driven OAuth2/OIDC client for social and enterprise federation. Providers are rows in the database,
/// so new IdPs need no code or redeploy. Authorization code + PKCE (S256) + state + nonce.
/// </summary>
public sealed class ExternalAuthService(
    IHttpClientFactory httpFactory,
    IMemoryCache cache,
    ISecretProtectorSecurity secrets,
    IOptions<NexidOptions> options,
    TimeProvider time)
{
    public const string HttpClientName = "external-idp";

    public string CallbackUri => new Uri(options.Value.PublicOriginUri, "api/auth/external/callback").ToString();

    public async Task<(string RedirectUrl, ExternalChallengeStateServices State)> BuildChallengeAsync(
        ExternalIdentityProvider provider, string returnUrl, string mode, Guid? linkUserId, CancellationToken ct, string? loginHint = null)
    {
        var endpoints = await ResolveEndpointsAsync(provider, ct);
        var verifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = new ExternalChallengeStateServices(
            provider.Id, provider.TenantId,
            Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(24)),
            verifier,
            Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(24)),
            returnUrl, mode, linkUserId, time.GetUtcNow().AddMinutes(10));

        var query = new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = provider.ClientId,
            ["redirect_uri"] = CallbackUri,
            ["scope"] = string.IsNullOrWhiteSpace(provider.Scopes) ? endpoints.DefaultScopes : provider.Scopes,
            ["state"] = state.State,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
        };
        if (provider.Kind != ExternalProviderKindDomain.GitHub) query["nonce"] = state.Nonce;
        if (endpoints.FormPost) query["response_mode"] = "form_post";
        // Home-realm discovery passes the address the user typed: the identity provider can pre-fill it (OIDC login_hint).
        if (!string.IsNullOrWhiteSpace(loginHint) && loginHint.Length <= 256 && provider.Kind != ExternalProviderKindDomain.GitHub) query["login_hint"] = loginHint.Trim();
        else if (provider.Kind == ExternalProviderKindDomain.Google) query["prompt"] = "select_account";

        return (QueryHelpers.AddQueryString(endpoints.Authorization, query), state);
    }

    public async Task<ExternalProfileServices> CompleteAsync(ExternalIdentityProvider provider, ExternalChallengeStateServices state, string code, string? appleUserJson, CancellationToken ct)
    {
        var endpoints = await ResolveEndpointsAsync(provider, ct);
        var http = httpFactory.CreateClient(HttpClientName);

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = CallbackUri,
            ["client_id"] = provider.ClientId,
            ["code_verifier"] = state.CodeVerifier,
        };
        var secret = provider.Kind == ExternalProviderKindDomain.Apple ? CreateAppleClientSecret(provider) : secrets.Unprotect(provider.ClientSecretProtected);
        if (!string.IsNullOrEmpty(secret)) form["client_secret"] = secret;

        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, endpoints.Token) { Content = new FormUrlEncodedContent(form) };
        tokenRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var tokenResponse = await http.SendAsync(tokenRequest, ct);
        var tokenBody = await tokenResponse.Content.ReadAsStringAsync(ct);
        if (!tokenResponse.IsSuccessStatusCode)
            throw new DomainValidationExceptionDomain($"The identity provider rejected the authorization code ({(int)tokenResponse.StatusCode}).");

        using var tokenJson = JsonDocument.Parse(tokenBody);
        var root = tokenJson.RootElement;
        if (root.TryGetProperty("error", out var error))
            throw new DomainValidationExceptionDomain($"Identity provider error: {error.GetString()}");
        var accessToken = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        var idToken = root.TryGetProperty("id_token", out var it) ? it.GetString() : null;

        if (provider.Kind == ExternalProviderKindDomain.GitHub)
            return await GetGitHubProfileAsync(http, accessToken ?? throw new DomainValidationExceptionDomain("No access token returned."), ct);

        var claims = idToken is null ? new Dictionary<string, JsonElement>() : ReadIdToken(idToken, provider, endpoints, state);
        if (endpoints.UserInfo is not null && accessToken is not null)
        {
            using var uiRequest = new HttpRequestMessage(HttpMethod.Get, endpoints.UserInfo);
            uiRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var uiResponse = await http.SendAsync(uiRequest, ct);
            if (uiResponse.IsSuccessStatusCode)
            {
                using var ui = JsonDocument.Parse(await uiResponse.Content.ReadAsStringAsync(ct));
                foreach (var p in ui.RootElement.EnumerateObject())
                {
                    if (p.NameEquals("sub") && claims.TryGetValue("sub", out var sub) && sub.GetString() != p.Value.GetString())
                        throw new DomainValidationExceptionDomain("UserInfo subject does not match the ID token.");
                    claims[p.Name] = p.Value.Clone();
                }
            }
        }

        var subject = Str(claims, "sub") ?? throw new DomainValidationExceptionDomain("The identity provider did not return a subject.");
        string? name = Str(claims, "name"), given = Str(claims, "given_name"), family = Str(claims, "family_name");

        // Apple only sends the name once, as a form field on the first authorization.
        if (provider.Kind == ExternalProviderKindDomain.Apple && !string.IsNullOrEmpty(appleUserJson))
        {
            try
            {
                using var apple = JsonDocument.Parse(appleUserJson);
                if (apple.RootElement.TryGetProperty("name", out var n))
                {
                    given ??= n.TryGetProperty("firstName", out var f) ? f.GetString() : null;
                    family ??= n.TryGetProperty("lastName", out var l) ? l.GetString() : null;
                }
            }
            catch (JsonException) { /* ignore malformed optional data */ }
        }

        var email = Str(claims, "email");
        var verified = Bool(claims, "email_verified");
        // Entra ID: "email" is not verified by default; treat preferred_username as an unverified hint only.
        if (provider.Kind == ExternalProviderKindDomain.Microsoft && email is null) email = Str(claims, "preferred_username");
        if (provider.Kind == ExternalProviderKindDomain.Microsoft && !claims.ContainsKey("email_verified")) verified = false;

        return new(subject, email, verified, name ?? string.Join(' ', new[] { given, family }.Where(s => !string.IsNullOrEmpty(s))).NullIfEmpty(), given, family);
    }

    private Dictionary<string, JsonElement> ReadIdToken(string idToken, ExternalIdentityProvider provider, ProviderEndpointsServices endpoints, ExternalChallengeStateServices state)
    {
        // Code flow with client authentication over TLS: OIDC Core §3.1.3.7 allows the TLS server
        // validation in lieu of signature checking. Claims (iss/aud/exp/nonce) are still validated.
        var jwt = new JsonWebToken(idToken);
        var now = time.GetUtcNow().UtcDateTime;
        if (jwt.ValidTo != DateTime.MinValue && jwt.ValidTo.AddMinutes(5) < now)
            throw new DomainValidationExceptionDomain("The ID token has expired.");
        if (!jwt.Audiences.Contains(provider.ClientId, StringComparer.Ordinal))
            throw new DomainValidationExceptionDomain("The ID token was issued for a different client.");
        if (endpoints.Issuer is not null && !endpoints.Issuer.Contains("{tenantid}", StringComparison.Ordinal)
            && !string.Equals(jwt.Issuer.TrimEnd('/'), endpoints.Issuer.TrimEnd('/'), StringComparison.Ordinal))
            throw new DomainValidationExceptionDomain("Unexpected ID token issuer.");
        // OIDC Core §3.1.3.7(11): the nonce we sent must be echoed back unchanged.
        if (!jwt.TryGetPayloadValue<string>("nonce", out var nonce) || !string.Equals(nonce, state.Nonce, StringComparison.Ordinal))
            throw new DomainValidationExceptionDomain("ID token nonce mismatch.");

        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(jwt.EncodedPayload));
        using var doc = JsonDocument.Parse(payload);
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone(), StringComparer.Ordinal);
    }

    private static async Task<ExternalProfileServices> GetGitHubProfileAsync(HttpClient http, string accessToken, CancellationToken ct)
    {
        async Task<JsonDocument> Get(string url)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.UserAgent.ParseAdd("Nexid-Identity/1.0");
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        }

        using var user = await Get("https://api.github.com/user");
        using var emails = await Get("https://api.github.com/user/emails");
        var primary = emails.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("primary").GetBoolean())
            .Select(e => new { Email = e.GetProperty("email").GetString(), Verified = e.GetProperty("verified").GetBoolean() })
            .FirstOrDefault();

        var u = user.RootElement;
        var name = u.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : u.GetProperty("login").GetString();
        return new(u.GetProperty("id").GetInt64().ToString(System.Globalization.CultureInfo.InvariantCulture), primary?.Email, primary?.Verified ?? false, name, null, null);
    }

    private async Task<ProviderEndpointsServices> ResolveEndpointsAsync(ExternalIdentityProvider p, CancellationToken ct)
    {
        switch (p.Kind)
        {
            case ExternalProviderKindDomain.Google:
                return new("https://accounts.google.com/o/oauth2/v2/auth", "https://oauth2.googleapis.com/token",
                    "https://openidconnect.googleapis.com/v1/userinfo", "openid email profile", "https://accounts.google.com", false);
            case ExternalProviderKindDomain.GitHub:
                return new("https://github.com/login/oauth/authorize", "https://github.com/login/oauth/access_token",
                    null, "read:user user:email", null, false);
            case ExternalProviderKindDomain.Apple:
                return new("https://appleid.apple.com/auth/authorize", "https://appleid.apple.com/auth/token",
                    null, "name email", "https://appleid.apple.com", true);
            case ExternalProviderKindDomain.Microsoft:
                var tenant = string.IsNullOrWhiteSpace(p.Authority) ? "common" : p.Authority.Trim();
                var issuer = tenant is "common" or "organizations" or "consumers" ? null : $"https://login.microsoftonline.com/{tenant}/v2.0";
                return new($"https://login.microsoftonline.com/{tenant}/oauth2/v2.0/authorize",
                    $"https://login.microsoftonline.com/{tenant}/oauth2/v2.0/token",
                    "https://graph.microsoft.com/oidc/userinfo", "openid email profile", issuer, false);
            case ExternalProviderKindDomain.Oidc:
                if (string.IsNullOrWhiteSpace(p.Authority)) throw new DomainValidationExceptionDomain("OIDC federation requires an authority (issuer) URL.");
                return await DiscoverAsync(p.Authority, ct);
            default:
                throw new DomainValidationExceptionDomain($"Unsupported provider kind {p.Kind}.");
        }
    }

    private async Task<ProviderEndpointsServices> DiscoverAsync(string authority, CancellationToken ct)
    {
        var key = $"oidc-discovery:{authority}";
        if (cache.TryGetValue(key, out ProviderEndpointsServices? cached)) return cached!;

        var http = httpFactory.CreateClient(HttpClientName);
        var url = authority.TrimEnd('/') + "/.well-known/openid-configuration";
        using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
        var r = doc.RootElement;
        var endpoints = new ProviderEndpointsServices(
            r.GetProperty("authorization_endpoint").GetString()!,
            r.GetProperty("token_endpoint").GetString()!,
            r.TryGetProperty("userinfo_endpoint", out var ui) ? ui.GetString() : null,
            "openid email profile",
            r.TryGetProperty("issuer", out var iss) ? iss.GetString() : authority,
            false);
        cache.Set(key, endpoints, TimeSpan.FromHours(1));
        return endpoints;
    }

    /// <summary>Sign in with Apple uses an ES256 JWT, signed with the developer key, as the client secret.</summary>
    private string CreateAppleClientSecret(ExternalIdentityProvider p)
    {
        var pem = secrets.Unprotect(p.ApplePrivateKeyProtected);
        if (string.IsNullOrEmpty(pem) || string.IsNullOrEmpty(p.AppleTeamId) || string.IsNullOrEmpty(p.AppleKeyId))
            throw new DomainValidationExceptionDomain("Apple sign-in requires Team ID, Key ID and the .p8 private key.");

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(pem);
        var key = new ECDsaSecurityKey(ecdsa)
        {
            KeyId = p.AppleKeyId,
            CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false },
        };
        var now = time.GetUtcNow().UtcDateTime;
        var handler = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false };
        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = p.AppleTeamId,
            Audience = "https://appleid.apple.com",
            IssuedAt = now,
            Expires = now.AddMinutes(5),
            Subject = new ClaimsIdentity([new Claim("sub", p.ClientId)]),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.EcdsaSha256),
        });
    }

    private static string? Str(Dictionary<string, JsonElement> claims, string name) =>
        claims.TryGetValue(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool Bool(Dictionary<string, JsonElement> claims, string name) =>
        claims.TryGetValue(name, out var v) && (v.ValueKind == JsonValueKind.True || (v.ValueKind == JsonValueKind.String && v.GetString() == "true"));

}
