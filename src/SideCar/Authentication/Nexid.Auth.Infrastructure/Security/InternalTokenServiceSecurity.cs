using System.Security.Claims;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Nexid.Auth.Security;

/// <summary>
/// Issues and validates the short-lived HS256 tokens that carry identity and tenant context between the gateway
/// and the services (header X-Nexid-Context), factor assertions and pending-MFA handles.
/// </summary>
public sealed class InternalTokenServiceSecurity : IInternalTokenServiceSecurity
{
    /// <summary>Development-only key; startup fails outside Development when no key is configured.</summary>
    private const string DevelopmentKey = "bmV4aWQtZGV2ZWxvcG1lbnQtb25seS1pbnRlcm5hbC1zaWduaW5nLWtleS0yMDI2";
    private const string IssuerPrefix = "nexid:";

    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false, MapInboundClaims = false };
    private readonly TimeProvider _time;
    private readonly SigningCredentials _credentials;

    public InternalTokenServiceSecurity(IOptions<InternalTokenOptionsSecurity> options, IHostEnvironment env, TimeProvider time, ILogger<InternalTokenServiceSecurity> logger)
    {
        _time = time;
        var configured = options.Value.SigningKey;
        if (string.IsNullOrWhiteSpace(configured))
        {
            if (!env.IsDevelopment()) throw new InvalidOperationException("Nexid:Internal:SigningKey must be configured.");
            logger.LogWarning("Using the built-in development internal signing key.");
            configured = DevelopmentKey;
        }
        var bytes = Convert.FromBase64String(configured);
        if (bytes.Length < 32) throw new InvalidOperationException("Nexid:Internal:SigningKey must be at least 256 bits.");
        Key = new SymmetricSecurityKey(bytes) { KeyId = "nexid-internal" };
        _credentials = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256);
        Issuer = IssuerPrefix + options.Value.Service;
        ServiceName = options.Value.Service;
    }

    public SymmetricSecurityKey Key { get; }
    public string Issuer { get; }
    public string ServiceName { get; }

    public static string IssuerFor(string service) => IssuerPrefix + service;

    public string Issue(IEnumerable<Claim> claims, string use, TimeSpan lifetime, string? audience = null)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var identity = new ClaimsIdentity(claims);
        identity.AddClaim(new Claim(NexidClaimsSecurity.Use, use));
        identity.AddClaim(new Claim(NexidClaimsSecurity.JwtId, Guid.NewGuid().ToString("N")));
        return _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Subject = identity,
            IssuedAt = now,
            NotBefore = now.AddSeconds(-5),
            Expires = now.Add(lifetime),
            SigningCredentials = _credentials,
        });
    }

    /// <summary>Validates signature, lifetime, issuer family and the expected token use.</summary>
    public async Task<ClaimsPrincipal?> ValidateAsync(string? token, string use, string? audience = null, IReadOnlyCollection<string>? allowedIssuers = null)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var result = await _handler.ValidateTokenAsync(token, Parameters(audience, allowedIssuers));
        if (!result.IsValid) return null;
        var principal = new ClaimsPrincipal(result.ClaimsIdentity);
        return principal.FindFirst(NexidClaimsSecurity.Use)?.Value == use ? principal : null;
    }

    public TokenValidationParameters Parameters(string? audience = null, IReadOnlyCollection<string>? allowedIssuers = null) => new()
    {
        ValidateIssuer = true,
        IssuerValidator = (issuer, _, _) =>
            issuer.StartsWith(IssuerPrefix, StringComparison.Ordinal) && (allowedIssuers is null || allowedIssuers.Contains(issuer))
                ? issuer
                : throw new SecurityTokenInvalidIssuerException($"Issuer '{issuer}' is not trusted."),
        ValidateAudience = audience is not null,
        ValidAudience = audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        IssuerSigningKey = Key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        NameClaimType = NexidClaimsSecurity.Name,
        RoleClaimType = NexidClaimsSecurity.AdminRole,
    };
}
