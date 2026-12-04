using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Nexid.Authz.Security;

/// <summary>Mints and describes the internal tokens (cached per minute, so calls do not sign on every request).</summary>
public sealed class InternalTokenServiceSecurity
{
    private readonly SymmetricSecurityKey _key;
    private readonly InternalTokenOptionsSecurity _options;
    private readonly TimeProvider _time;
    private readonly string _service;
    private (string Token, DateTimeOffset Expires) _cached;
    private readonly Lock _gate = new();

    public InternalTokenServiceSecurity(IOptions<InternalTokenOptionsSecurity> options, IHostEnvironment environment, TimeProvider time, ServiceIdentitySecurity identity)
    {
        _options = options.Value;
        _time = time;
        _service = identity.Name;
        _key = SigningKey(_options, environment);
    }

    public static SymmetricSecurityKey SigningKey(InternalTokenOptionsSecurity options, IHostEnvironment environment)
    {
        var key = options.SigningKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException($"{InternalTokenOptionsSecurity.Section}:SigningKey is required outside Development.");
            key = InternalTokenOptionsSecurity.DevelopmentKey;
        }
        var bytes = Encoding.UTF8.GetBytes(key);
        if (bytes.Length < 32) throw new InvalidOperationException($"{InternalTokenOptionsSecurity.Section}:SigningKey must be at least 32 bytes.");
        return new SymmetricSecurityKey(bytes) { KeyId = "authz-internal" };
    }

    public string Token()
    {
        var now = _time.GetUtcNow();
        lock (_gate)
        {
            if (_cached.Token is not null && _cached.Expires - now > TimeSpan.FromSeconds(30)) return _cached.Token;
            var expires = now + _options.Lifetime;
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = InternalTokenOptionsSecurity.Issuer,
                Audience = InternalTokenOptionsSecurity.Audience,
                IssuedAt = now.UtcDateTime,
                NotBefore = now.UtcDateTime,
                Expires = expires.UtcDateTime,
                Subject = new ClaimsIdentity([new Claim(AuthzClaimsSecurity.Service, _service)]),
                SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
            });
            _cached = (token, expires);
            return token;
        }
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidIssuer = InternalTokenOptionsSecurity.Issuer,
        ValidAudience = InternalTokenOptionsSecurity.Audience,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = AuthzClaimsSecurity.Service,
    };
}

/// <summary>Name of the running service (svc claim of the tokens it mints).</summary>
public sealed record ServiceIdentitySecurity(string Name);
