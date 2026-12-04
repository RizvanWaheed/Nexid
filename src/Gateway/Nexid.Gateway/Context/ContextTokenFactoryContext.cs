using System.Globalization;
using System.Security.Claims;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;

namespace Nexid.Gateway.Context;

/// <summary>Mints the short-lived internal context token that downstream services trust (X-Nexid-Context).</summary>
public sealed class ContextTokenFactoryContext(InternalTokenServiceSecurity tokens)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

    public string ForUser(SessionIntrospectionContracts session, Guid effectiveTenantId)
    {
        var claims = new List<Claim>
        {
            new(NexidClaimsSecurity.Subject, session.UserId.ToString()),
            new(NexidClaimsSecurity.TenantId, effectiveTenantId.ToString()),
            new(NexidClaimsSecurity.HomeTenantId, session.TenantId.ToString()),
            new(NexidClaimsSecurity.SessionId, session.SessionId.ToString()),
            new(NexidClaimsSecurity.AuthTime, session.AuthTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
            new(NexidClaimsSecurity.AdminRole, session.AdminRole.ToString()),
            new(NexidClaimsSecurity.Name, session.DisplayName),
        };
        claims.AddRange(session.Amr.Select(m => new Claim(NexidClaimsSecurity.AuthMethod, m)));
        return tokens.Issue(claims, TokenUsesSecurity.User, Lifetime);
    }

    public string ForAnonymous(Guid? tenantId)
    {
        var claims = new List<Claim>();
        if (tenantId is Guid tid) claims.Add(new Claim(NexidClaimsSecurity.TenantId, tid.ToString()));
        return tokens.Issue(claims, TokenUsesSecurity.Anonymous, Lifetime);
    }
}
