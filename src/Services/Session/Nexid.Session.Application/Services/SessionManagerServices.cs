using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Session.Application.Abstractions;
using Nexid.Session.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Session.Application.Services;

/// <summary>Creates, validates and revokes server-side sessions.</summary>
public sealed class SessionManagerServices(ISessionDbContextAbstractions db, ITenantDirectoryTenancy tenants, IMemoryCache cache, TimeProvider time)
{
    private static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(1);

    public async Task<(UserSession Session, string Token)> CreateAsync(UserDtoContracts user, IEnumerable<string> amr, bool persistent, string? ip, string? userAgent, CancellationToken ct)
    {
        var tenant = await tenants.GetByIdAsync(user.TenantId, ct) ?? throw new NotFoundExceptionDomain("Tenant");
        var policy = tenant.SessionPolicy;
        var now = time.GetUtcNow();

        var active = await db.Sessions.IgnoreQueryFilters()
            .Where(s => s.UserId == user.Id && s.RevokedAt == null && s.ExpiresAt > now)
            .OrderBy(s => s.CreatedAt).Select(s => s.Id).ToListAsync(ct);
        var overflow = active.Count - Math.Max(1, policy.MaxSessionsPerUser) + 1;
        if (overflow > 0)
        {
            var oldest = active.Take(overflow).ToList();
            await RevokeWhereAsync(db.Sessions.IgnoreQueryFilters().Where(s => oldest.Contains(s.Id)), null, "session_limit", ct);
        }

        var token = SessionTokensServices.Generate();
        var session = new UserSession
        {
            TenantId = user.TenantId,
            UserId = user.Id,
            TokenHash = SessionTokensServices.Hash(token),
            UserName = user.UserName,
            DisplayName = user.DisplayName,
            AdminRole = user.AdminRole,
            CreatedAt = now,
            LastSeenAt = now,
            AuthTime = now,
            Persistent = persistent,
            ExpiresAt = persistent ? now.AddDays(policy.RememberMeDays) : now.AddHours(policy.AbsoluteLifetimeHours),
            IpAddress = ip,
            UserAgent = userAgent is { Length: > 512 } ? userAgent[..512] : userAgent,
            DeviceLabel = UserAgentParserServices.Describe(userAgent),
            AuthMethods = amr.Distinct(StringComparer.Ordinal).ToList(),
        };
        db.Sessions.Add(session);
        await db.SaveChangesAsync(ct);
        return (session, token);
    }

    public async Task<SessionIntrospectionContracts?> IntrospectAsync(string token, CancellationToken ct)
    {
        var hash = SessionTokensServices.Hash(token);
        var session = await db.Sessions.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null || !await IsActiveAsync(session, ct)) return null;
        await TouchAsync(session, ct);
        return new SessionIntrospectionContracts(true, session.Id, session.UserId, session.TenantId, session.DisplayName, session.AdminRole, session.AuthMethods, session.AuthTime);
    }

    public async Task<bool> IsActiveAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await db.Sessions.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        return session is not null && await IsActiveAsync(session, ct);
    }

    private async Task<bool> IsActiveAsync(UserSession session, CancellationToken ct)
    {
        var tenant = await tenants.GetByIdAsync(session.TenantId, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return false;
        return session.IsActive(time.GetUtcNow(), TimeSpan.FromMinutes(tenant.SessionPolicy.IdleTimeoutMinutes));
    }

    private async Task TouchAsync(UserSession session, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        if (now - session.LastSeenAt < TouchInterval || cache.TryGetValue($"touch:{session.Id}", out _)) return;
        cache.Set($"touch:{session.Id}", true, TouchInterval);
        await db.Sessions.IgnoreQueryFilters().Where(s => s.Id == session.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastSeenAt, now), ct);
    }

    /// <summary>
    /// Step-up: adds the new methods and rotates the session token, so a token captured before the upgrade never carries
    /// MFA and edge caches keyed by the old token cannot serve the pre-upgrade state.
    /// </summary>
    public async Task<(UserSession Session, string Token)> AddAuthMethodsAsync(Guid sessionId, IEnumerable<string> methods, CancellationToken ct)
    {
        var session = await db.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.RevokedAt == null, ct)
                      ?? throw new NotFoundExceptionDomain("Session");
        var token = SessionTokensServices.Generate();
        session.TokenHash = SessionTokensServices.Hash(token);
        session.AuthMethods = session.AuthMethods.Union(methods).ToList();
        session.AuthTime = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return (session, token);
    }

    public Task<List<UserSession>> ListActiveAsync(Guid? userId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var query = db.Sessions.AsNoTracking().Where(s => s.RevokedAt == null && s.ExpiresAt > now);
        if (userId is Guid id) query = query.Where(s => s.UserId == id);
        return query.OrderByDescending(s => s.LastSeenAt).Take(2000).ToListAsync(ct);
    }

    public Task<int> RevokeByTokenAsync(string token, string reason, CancellationToken ct)
    {
        var hash = SessionTokensServices.Hash(token);
        return RevokeWhereAsync(db.Sessions.IgnoreQueryFilters().Where(s => s.TokenHash == hash), null, reason, ct);
    }

    /// <summary>Tenant-filtered: callers can only revoke sessions of the current tenant.</summary>
    public Task<int> RevokeAsync(IEnumerable<Guid> sessionIds, Guid? revokedBy, string reason, CancellationToken ct)
    {
        var ids = sessionIds.Distinct().ToList();
        return ids.Count == 0 ? Task.FromResult(0) : RevokeWhereAsync(db.Sessions.Where(s => ids.Contains(s.Id)), revokedBy, reason, ct);
    }

    public Task<int> RevokeAllForUserAsync(Guid userId, Guid? exceptSessionId, Guid? revokedBy, string reason, CancellationToken ct) =>
        RevokeWhereAsync(db.Sessions.IgnoreQueryFilters().Where(s => s.UserId == userId && s.Id != exceptSessionId), revokedBy, reason, ct);

    private Task<int> RevokeWhereAsync(IQueryable<UserSession> query, Guid? revokedBy, string reason, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return query.Where(s => s.RevokedAt == null).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.RevokedAt, now)
            .SetProperty(x => x.RevokedBy, revokedBy)
            .SetProperty(x => x.RevokedReason, reason), ct);
    }
}
