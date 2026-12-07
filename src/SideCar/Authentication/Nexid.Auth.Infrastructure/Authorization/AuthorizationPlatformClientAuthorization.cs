using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Deployment;

namespace Nexid.Auth.Authorization;

/// <summary>
/// Calls the authorization decision service's internal API with a short-lived service token of the authorization
/// platform (HS256, issuer <c>nexid-authz-internal</c>, <c>svc</c> = this Nexid service) and the tenant in
/// <c>X-Authz-Tenant</c>. The two platforms keep separate keys for their own services; this is the only bridge.
/// </summary>
public sealed class AuthorizationPlatformClientAuthorization
{
    public const string Service = "authorization";
    private const string Issuer = "nexid-authz-internal";
    private const string Audience = "nexid-authz";

    /// <summary>Same conventions as the authorization services: camelCase, snake_case enums, nulls omitted.</summary>
    public static readonly JsonSerializerOptions Json = CreateJson();

    private readonly HttpClient _http;
    private readonly SymmetricSecurityKey? _key;
    private readonly string _service;
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();
    private (string Token, DateTimeOffset Expires) _cached;

    public AuthorizationPlatformClientAuthorization(HttpClient http, IOptions<AuthorizationPlatformOptionsAuthorization> options, IConfiguration configuration,
        IHostEnvironment environment, TimeProvider time)
    {
        _http = http;
        _time = time;
        _service = "nexid:" + environment.ApplicationName;
        var key = options.Value.SigningKey ?? configuration["Authz:Internal:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) && environment.IsDevelopment()) key = AuthorizationPlatformOptionsAuthorization.DevelopmentKey;
        // Without a key (identity-only deployments) the bridge is simply not configured; nothing fails at start-up.
        if (!string.IsNullOrWhiteSpace(key))
        {
            var bytes = Encoding.UTF8.GetBytes(key);
            if (bytes.Length < 32) throw new InvalidOperationException("The authorization signing key must be at least 32 bytes.");
            _key = new SymmetricSecurityKey(bytes) { KeyId = "authz-internal" };
        }
        IsConfigured = _key is not null && options.Value.Enabled;
    }

    /// <summary>False when no signing key is configured outside Development, or <c>Nexid:Authorization:Enabled</c> is false.</summary>
    public bool IsConfigured { get; }

    /// <summary>GET/PUT/POST a JSON resource of the decision service. Non-2xx answers become <see cref="RemoteServiceExceptionDomain"/>.</summary>
    public async Task<TResponse> SendAsync<TResponse>(HttpMethod method, string path, Guid tenantId, object? body, CancellationToken ct)
    {
        if (!IsConfigured)
            throw new RemoteServiceExceptionDomain(Service, 503, "authorization_not_configured",
                "The authorization services are not configured (Nexid:Authorization:SigningKey).");
        using var message = new HttpRequestMessage(method, path.TrimStart('/'));
        if (body is not null) message.Content = JsonContent.Create(body, body.GetType(), options: Json);
        message.Headers.Authorization = new("Bearer", Token());
        message.Headers.Add("X-Authz-Tenant", tenantId.ToString());
        using var response = await _http.SendAsync(message, ct);
        if (!response.IsSuccessStatusCode) throw await ProblemAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(Json, ct)
               ?? throw new RemoteServiceExceptionDomain(Service, 502, "empty_response", "The authorization service returned an empty answer.");
    }

    private static async Task<RemoteServiceExceptionDomain> ProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        string code = "authorization_error", detail = $"The authorization service answered {status}.";
        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String) code = c.GetString()!;
            if (doc.RootElement.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String) detail = t.GetString()!;
            if (doc.RootElement.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String) detail = d.GetString()!;
        }
        catch (JsonException)
        {
            // Not a problem document.
        }
        return new RemoteServiceExceptionDomain(Service, status is >= 400 and < 500 ? status : 502, code, detail);
    }

    private string Token()
    {
        var now = _time.GetUtcNow();
        lock (_gate)
        {
            if (_cached.Token is not null && _cached.Expires - now > TimeSpan.FromSeconds(30)) return _cached.Token;
            var expires = now.AddMinutes(2);
            _cached = (new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = Audience,
                IssuedAt = now.UtcDateTime,
                NotBefore = now.UtcDateTime,
                Expires = expires.UtcDateTime,
                Subject = new ClaimsIdentity([new Claim("svc", _service)]),
                SigningCredentials = new SigningCredentials(_key!, SecurityAlgorithms.HmacSha256),
            }), expires);
            return _cached.Token;
        }
    }

    private static JsonSerializerOptions CreateJson()
    {
        var o = new JsonSerializerOptions(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
        o.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return o;
    }
}

public static class AuthorizationPlatformExtensionsAuthorization
{
    /// <summary>
    /// <see cref="AuthorizationPlatformClientAuthorization"/> to the decision service: <c>Nexid:Authorization:DecisionAddress</c>, else
    /// Aspire's <c>services:authz-decision:http:0</c>, else <c>http://authz-decision:8080</c>.
    /// </summary>
    public static IServiceCollection AddAuthorizationPlatform(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AuthorizationPlatformOptionsAuthorization.Section);
        services.AddOptions<AuthorizationPlatformOptionsAuthorization>().Bind(section);
        // Without the decision point (Nexid:Modules) the bridge is off: tokens carry no authz_* claims and the console hides
        // the access profile, instead of every token request waiting for a service that does not exist.
        if (!DeployedModulesDeployment.From(configuration).IsDeployed(ModuleCatalogDeployment.AuthorizationDecision))
            services.PostConfigure<AuthorizationPlatformOptionsAuthorization>(o => o.Enabled = false);
        var address = section["DecisionAddress"] is { Length: > 0 } explicitAddress ? explicitAddress
            : configuration["services:authz-decision:http:0"] is { Length: > 0 } aspire ? aspire
            : "http://authz-decision:8080";
        services.AddHttpClient<AuthorizationPlatformClientAuthorization>(c =>
        {
            c.BaseAddress = new Uri(address.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(10);
        });
        return services;
    }
}
