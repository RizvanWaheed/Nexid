using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Services;

/// <summary>Effective access = direct role assignments + roles granted to the user's groups + group memberships.</summary>
public sealed class EntitlementService(IDirectoryDbContextAbstractions db, TimeProvider time)
{
    public async Task<List<Guid>> GetActiveGroupIdsAsync(Guid userId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return await db.GroupMemberships.Where(m => m.UserId == userId && (m.ExpiresAt == null || m.ExpiresAt > now)).Select(m => m.GroupId).ToListAsync(ct);
    }

    public async Task<ClaimsDataDtoContracts?> GetClaimsDataAsync(Guid userId, Guid applicationId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return null;
        var now = time.GetUtcNow();
        var groupIds = await GetActiveGroupIdsAsync(userId, ct);
        var groupNames = await db.Groups.Where(g => groupIds.Contains(g.Id)).Select(g => g.Name).OrderBy(n => n).ToListAsync(ct);
        var roles = await db.RoleAssignments
            .Where(a => a.AppRole!.ApplicationId == applicationId
                        && (a.UserId == userId || (a.GroupId != null && groupIds.Contains(a.GroupId.Value)))
                        && (a.ExpiresAt == null || a.ExpiresAt > now))
            .Select(a => a.AppRole!.Name).Distinct().OrderBy(n => n).ToListAsync(ct);
        return new ClaimsDataDtoContracts(user.ToDto(), groupIds, groupNames, roles);
    }

    public async Task<List<EntitlementViewContracts>> GetEntitlementsAsync(Guid userId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var memberships = await db.GroupMemberships.AsNoTracking().Include(m => m.Group)
            .Where(m => m.UserId == userId && (m.ExpiresAt == null || m.ExpiresAt > now)).ToListAsync(ct);
        var groupIds = memberships.Select(m => m.GroupId).ToList();
        var assignments = await db.RoleAssignments.AsNoTracking().Include(a => a.AppRole)
            .Where(a => (a.UserId == userId || (a.GroupId != null && groupIds.Contains(a.GroupId.Value))) && (a.ExpiresAt == null || a.ExpiresAt > now))
            .ToListAsync(ct);
        var appIds = assignments.Select(a => a.AppRole!.ApplicationId).Distinct().ToList();
        var apps = await db.Applications.AsNoTracking().Where(a => appIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, ct);

        var result = memberships
            .Select(m => new EntitlementViewContracts(null, m.GroupId, null, null, m.Group!.Name, "group", m.Source, m.AddedAt, m.ExpiresAt, false))
            .ToList();
        result.AddRange(assignments.Select(a => new EntitlementViewContracts(a.Id, a.GroupId, a.AppRole!.ApplicationId, apps.GetValueOrDefault(a.AppRole.ApplicationId),
            a.AppRole.Name, "app_role", a.Source, a.GrantedAt, a.ExpiresAt, a.GroupId is not null)));
        return result;
    }

    public async Task<List<CatalogItemDtoContracts>> GetCatalogAsync(CancellationToken ct)
    {
        var apps = await db.Applications.AsNoTracking().Where(a => a.Enabled).ToDictionaryAsync(a => a.Id, ct);
        var roles = (await db.AppRoles.AsNoTracking().Where(r => r.Requestable).ToListAsync(ct))
            .Where(r => apps.ContainsKey(r.ApplicationId))
            .Select(r => new CatalogItemDtoContracts(r.Id, "app_role", r.Name, r.Description, apps[r.ApplicationId].DisplayName, true, r.MaxDurationDays,
                apps[r.ApplicationId].OwnerUserId, r.Privileged));
        var groups = await db.Groups.AsNoTracking().Where(g => g.Requestable)
            .Select(g => new CatalogItemDtoContracts(g.Id, "group", g.Name, g.Description, null, true, null, g.OwnerUserId, false)).ToListAsync(ct);
        return [.. roles, .. groups];
    }

    public async Task<CatalogItemDtoContracts?> GetCatalogItemAsync(string kind, Guid id, CancellationToken ct)
    {
        if (kind == "app_role")
        {
            var role = await db.AppRoles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
            if (role is null) return null;
            var app = await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.Id == role.ApplicationId, ct);
            return new CatalogItemDtoContracts(role.Id, kind, role.Name, role.Description, app?.DisplayName, role.Requestable && app?.Enabled != false, role.MaxDurationDays, app?.OwnerUserId, role.Privileged);
        }
        var group = await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        return group is null ? null : new CatalogItemDtoContracts(group.Id, "group", group.Name, group.Description, null, group.Requestable, null, group.OwnerUserId, false);
    }

    public async Task GrantAsync(GrantEntitlementRequestContracts r, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(u => u.Id == r.UserId && u.Status == UserStatusDomain.Active, ct)) throw new NotFoundExceptionDomain("Active user");
        if (r.AppRoleId is Guid roleId)
        {
            if (!await db.AppRoles.AnyAsync(x => x.Id == roleId, ct)) throw new NotFoundExceptionDomain("Application role");
            var existing = await db.RoleAssignments.FirstOrDefaultAsync(a => a.UserId == r.UserId && a.AppRoleId == roleId, ct);
            if (existing is null)
                db.RoleAssignments.Add(new RoleAssignment { AppRoleId = roleId, UserId = r.UserId, Source = r.Source, GrantedBy = r.GrantedBy, GrantedAt = time.GetUtcNow(), ExpiresAt = r.ExpiresAt, AccessRequestId = r.AccessRequestId });
            else if (existing.ExpiresAt is not null)
                existing.ExpiresAt = r.ExpiresAt is null || r.ExpiresAt > existing.ExpiresAt ? r.ExpiresAt : existing.ExpiresAt;
        }
        else if (r.GroupId is Guid groupId)
        {
            if (!await db.Groups.AnyAsync(g => g.Id == groupId, ct)) throw new NotFoundExceptionDomain("Group");
            var existing = await db.GroupMemberships.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == r.UserId, ct);
            if (existing is null)
                db.GroupMemberships.Add(new GroupMembership { GroupId = groupId, UserId = r.UserId, Source = r.Source, AddedAt = time.GetUtcNow(), ExpiresAt = r.ExpiresAt, AccessRequestId = r.AccessRequestId });
            else if (existing.ExpiresAt is not null)
                existing.ExpiresAt = r.ExpiresAt is null || r.ExpiresAt > existing.ExpiresAt ? r.ExpiresAt : existing.ExpiresAt;
        }
        else
        {
            throw new DomainValidationExceptionDomain("Grant a role or a group.");
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> RevokeAsync(RevokeEntitlementRequestContracts r, CancellationToken ct) =>
        r.RoleAssignmentId is Guid aid
            ? await db.RoleAssignments.Where(a => a.Id == aid).ExecuteDeleteAsync(ct)
            : r.GroupId is Guid gid
                ? await db.GroupMemberships.Where(m => m.GroupId == gid && m.UserId == r.UserId && m.Source != AssignmentSourceDomain.Directory).ExecuteDeleteAsync(ct)
                : 0;

    public async Task<List<ReviewSourceItemContracts>> GetReviewSourceAsync(Guid? applicationId, Guid? groupId, CancellationToken ct)
    {
        if (applicationId is Guid appId)
        {
            return await db.RoleAssignments.AsNoTracking().Where(a => a.AppRole!.ApplicationId == appId && a.UserId != null)
                .Select(a => new ReviewSourceItemContracts(a.UserId!.Value, a.Id, null, "Role '" + a.AppRole!.Name + "'")).ToListAsync(ct);
        }
        return await db.GroupMemberships.AsNoTracking().Where(m => m.GroupId == groupId && m.Source != AssignmentSourceDomain.Directory)
            .Select(m => new ReviewSourceItemContracts(m.UserId, null, m.GroupId, "Member of '" + m.Group!.Name + "'")).ToListAsync(ct);
    }

    public async Task<List<EntitlementReportRowContracts>> GetEntitlementReportAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var apps = await db.Applications.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.DisplayName, ct);
        var direct = await db.RoleAssignments.AsNoTracking().Include(a => a.AppRole)
            .Where(a => a.UserId != null && (a.ExpiresAt == null || a.ExpiresAt > now))
            .Join(db.Users, a => a.UserId, u => u.Id, (a, u) => new { a, u.UserName }).ToListAsync(ct);
        var viaGroup = await db.RoleAssignments.AsNoTracking().Include(a => a.AppRole)
            .Where(a => a.GroupId != null && (a.ExpiresAt == null || a.ExpiresAt > now))
            .Join(db.GroupMemberships.Where(m => m.ExpiresAt == null || m.ExpiresAt > now), a => a.GroupId, m => m.GroupId, (a, m) => new { a, m })
            .Join(db.Users, x => x.m.UserId, u => u.Id, (x, u) => new { x.a, x.m.UserId, u.UserName, GroupName = x.m.Group!.Name }).ToListAsync(ct);

        return
        [
            .. direct.Select(x => new EntitlementReportRowContracts(x.a.UserId!.Value, x.UserName, apps.GetValueOrDefault(x.a.AppRole!.ApplicationId) ?? "?", x.a.AppRole.Name,
                "direct", x.a.Source, x.a.GrantedAt, x.a.ExpiresAt, x.a.AppRole.Privileged)),
            .. viaGroup.Select(x => new EntitlementReportRowContracts(x.UserId, x.UserName, apps.GetValueOrDefault(x.a.AppRole!.ApplicationId) ?? "?", x.a.AppRole.Name,
                "group:" + x.GroupName, x.a.Source, x.a.GrantedAt, x.a.ExpiresAt, x.a.AppRole.Privileged)),
        ];
    }
}
