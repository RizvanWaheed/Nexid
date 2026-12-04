using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;

namespace Nexid.Gateway.Context;

/// <summary>
/// Resolves the tenant of a request.
/// • /api/admin, /api/account and /api/session/step-up: only from the session (cannot be spoofed); tenant admins may act on a
///   descendant tenant through X-Nexid-Act-As (hierarchy delegation).
/// • Everything else: X-Tenant header, ?tenant= query, subdomain of Nexid:BaseDomain, then the session.
/// /connect/* is re-resolved from the client application by the Identity service.
/// </summary>
public sealed class TenantResolverContext(ITenantDirectoryTenancy tenants, IOptions<NexidOptions> options)
{
    public async Task<TenantResolutionContext> ResolveAsync(HttpContext http, SessionIntrospectionContracts? session)
    {
        var path = http.Request.Path;
        var ct = http.RequestAborted;

        if (IsSessionScoped(path))
        {
            if (session is null) return new(null, false, false);
            var home = await tenants.GetByIdAsync(session.TenantId, ct);
            if (home is null) return new(null, false, false);

            if (path.StartsWithSegments("/api/admin")
                && session.AdminRole == AdminRoleDomain.TenantAdmin
                && Guid.TryParse(http.Request.Headers[NexidHeadersSecurity.ActAs].FirstOrDefault(), out var actAs)
                && actAs != home.Id
                && await tenants.IsSelfOrDescendantAsync(home.Id, actAs, ct)
                && await tenants.GetByIdAsync(actAs, ct) is { } child)
            {
                return new(child, true, true);
            }
            return new(home, false, true);
        }

        var slug = http.Request.Headers[NexidHeadersSecurity.Tenant].FirstOrDefault()
                   ?? http.Request.Query["tenant"].FirstOrDefault()
                   ?? FromHost(http.Request.Host.Host, options.Value.BaseDomain);
        if (!string.IsNullOrWhiteSpace(slug))
        {
            var tenant = await tenants.GetBySlugAsync(slug, ct);
            return new(tenant, false, tenant is not null && session?.TenantId == tenant.Id);
        }

        if (session is not null && await tenants.GetByIdAsync(session.TenantId, ct) is { } own) return new(own, false, true);
        return new(null, false, false);
    }

    public static bool IsSessionScoped(PathString path) =>
        path.StartsWithSegments("/api/admin") || path.StartsWithSegments("/api/account") || path.StartsWithSegments("/api/session/step-up");

    public static string? FromHost(string host, string? baseDomain)
    {
        if (string.IsNullOrEmpty(baseDomain)) return null;
        var suffix = "." + baseDomain.TrimStart('.');
        return host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && host.Length > suffix.Length
            ? host[..^suffix.Length].Split('.')[^1]
            : null;
    }
}
