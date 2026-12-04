using System.Globalization;
using System.Security.Claims;

namespace Nexid.Auth.Security;

/// <summary>Used by authentication-method services to prove a verified factor to the Session service.</summary>
public sealed class AssertionIssuerSecurity(InternalTokenServiceSecurity tokens) : IAssertionIssuerSecurity
{
    public const string Audience = "nexid:session";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

    public string Issue(Guid userId, Guid tenantId, IEnumerable<string> amr, AssertionStageSecurity stage, Guid? pendingId = null)
    {
        var claims = new List<Claim>
        {
            new(NexidClaimsSecurity.Subject, userId.ToString()),
            new(NexidClaimsSecurity.TenantId, tenantId.ToString()),
            new(NexidClaimsSecurity.Stage, ((int)stage).ToString(CultureInfo.InvariantCulture)),
        };
        claims.AddRange(amr.Distinct(StringComparer.Ordinal).Select(m => new Claim(NexidClaimsSecurity.AuthMethod, m)));
        if (pendingId is Guid pid) claims.Add(new Claim(NexidClaimsSecurity.PendingId, pid.ToString()));
        return tokens.Issue(claims, TokenUsesSecurity.Factor, Lifetime, Audience);
    }

    public async Task<FactorAssertionSecurity?> ValidateAsync(string? token)
    {
        var principal = await tokens.ValidateAsync(token, TokenUsesSecurity.Factor, Audience, AssertionPolicySecurity.TrustedIssuers);
        if (principal is null) return null;
        if (!Guid.TryParse(principal.FindFirstValue(NexidClaimsSecurity.Subject), out var userId)
            || !Guid.TryParse(principal.FindFirstValue(NexidClaimsSecurity.TenantId), out var tenantId)
            || !int.TryParse(principal.FindFirstValue(NexidClaimsSecurity.Stage), NumberStyles.Integer, CultureInfo.InvariantCulture, out var stage)
            || !Enum.IsDefined((AssertionStageSecurity)stage))
            return null;

        Guid? pid = Guid.TryParse(principal.FindFirstValue(NexidClaimsSecurity.PendingId), out var p) ? p : null;
        var expires = long.TryParse(principal.FindFirstValue("exp"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var exp)
            ? DateTimeOffset.FromUnixTimeSeconds(exp) : DateTimeOffset.UtcNow.Add(Lifetime);
        return new FactorAssertionSecurity(
            principal.FindFirstValue("iss") ?? string.Empty,
            principal.FindFirstValue(NexidClaimsSecurity.JwtId) ?? string.Empty,
            userId, tenantId,
            principal.FindAll(NexidClaimsSecurity.AuthMethod).Select(c => c.Value).ToList(),
            (AssertionStageSecurity)stage, pid, expires);
    }
}
