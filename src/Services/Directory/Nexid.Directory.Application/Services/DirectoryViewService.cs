using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Contracts;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Services;

/// <summary>Bulk projection for directory protocols, in four set-based queries regardless of directory size.</summary>
public sealed class DirectoryViewService(IDirectoryDbContextAbstractions db, TimeProvider time)
{
    public const int MaxUsers = 100_000;

    public async Task<DirectoryViewContracts> GetAsync(Guid applicationId, bool assignedOnly, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var users = await db.Users.AsNoTracking().Where(u => u.Status == UserStatusDomain.Active && !u.Pseudonymized)
            .OrderBy(u => u.UserName).Take(MaxUsers).ToListAsync(ct);
        var memberships = await db.GroupMemberships.AsNoTracking().Where(m => m.ExpiresAt == null || m.ExpiresAt > now)
            .Select(m => new { m.UserId, m.GroupId }).ToListAsync(ct);
        var groupsByUser = memberships.GroupBy(m => m.UserId).ToDictionary(g => g.Key, g => g.Select(m => m.GroupId).ToList());

        var assignments = await db.RoleAssignments.AsNoTracking()
            .Where(a => a.AppRole!.ApplicationId == applicationId && (a.ExpiresAt == null || a.ExpiresAt > now))
            .Select(a => new { a.UserId, a.GroupId, Role = a.AppRole!.Name }).ToListAsync(ct);
        var rolesByUser = assignments.Where(a => a.UserId != null).GroupBy(a => a.UserId!.Value).ToDictionary(g => g.Key, g => g.Select(a => a.Role).ToHashSet());
        var rolesByGroup = assignments.Where(a => a.GroupId != null).GroupBy(a => a.GroupId!.Value).ToDictionary(g => g.Key, g => g.Select(a => a.Role).ToList());

        var result = new List<DirectoryViewUserContracts>(users.Count);
        foreach (var u in users)
        {
            var groups = groupsByUser.GetValueOrDefault(u.Id) ?? [];
            var roles = rolesByUser.GetValueOrDefault(u.Id) ?? [];
            foreach (var g in groups)
                if (rolesByGroup.TryGetValue(g, out var groupRoles)) roles.UnionWith(groupRoles);
            if (assignedOnly && roles.Count == 0) continue;
            result.Add(new DirectoryViewUserContracts(u.Id, u.UserName, u.Email, u.ResolveDisplayName(), u.GivenName, u.FamilyName, u.Department, u.JobTitle,
                u.PhoneNumber, u.Locale, u.ExternalId, groups, roles.Order().ToList()));
        }

        var groupsList = await db.Groups.AsNoTracking().OrderBy(g => g.Name).Select(g => new DirectoryViewGroupContracts(g.Id, g.Name, g.Description)).ToListAsync(ct);
        return new DirectoryViewContracts(result, groupsList, now);
    }
}
