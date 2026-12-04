using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Services;

/// <summary>
/// Inbound provisioning (SCIM) against the directory: joiner/mover/leaver driven by an HR system or upstream IdP.
/// Deprovisioned identities are invisible to the client; re-creating one with the same user name re-hires it.
/// </summary>
public sealed class ProvisioningService(IDirectoryDbContextAbstractions db, UserService users, IAuditPublisherAuditing audit, TimeProvider time)
{
    public const int MaxPageSize = 500;

    public async Task<ProvisionedUserPageContracts> QueryUsersAsync(ProvisioningQueryContracts query, CancellationToken ct)
    {
        var q = Visible();
        foreach (var c in query.Conditions) q = Apply(q, c);
        var total = await q.CountAsync(ct);
        var page = await q.OrderBy(u => u.CreatedAt).ThenBy(u => u.Id)
            .Skip(Math.Max(query.StartIndex, 1) - 1).Take(Math.Clamp(query.Count, 0, MaxPageSize)).ToListAsync(ct);
        return new ProvisionedUserPageContracts(total, await ToDtosAsync(page, ct));
    }

    public async Task<ProvisionedUserContracts?> GetUserAsync(Guid id, CancellationToken ct) =>
        await Visible().FirstOrDefaultAsync(u => u.Id == id, ct) is { } u ? (await ToDtosAsync([u], ct))[0] : null;

    public async Task<ProvisionedUserContracts> CreateUserAsync(ProvisionUserRequestContracts r, CancellationToken ct)
    {
        var normalized = User.Normalize(r.UserName);
        var leaver = await db.Users.FirstOrDefaultAsync(u => u.NormalizedUserName == normalized && u.Status == UserStatusDomain.Deprovisioned && !u.Pseudonymized, ct);
        User user;
        if (leaver is not null)
        {
            user = leaver; // re-hire keeps the identity (and its audit history)
            await ApplyAsync(user, r, ct);
            if (r.Active) await users.ReactivateAsync(user, ct);
        }
        else
        {
            user = await users.CreateAsync(new CreateUserRequestContracts(r.Email ?? r.UserName, r.UserName, r.DisplayName, r.GivenName, r.FamilyName, r.Department,
                r.JobTitle, IdentitySourceDomain.Scim, r.ConnectorId, r.ExternalId, EmailConfirmed: r.Email is not null, TermsAccepted: true), ct);
            user.PhoneNumber = r.PhoneNumber;
            user.Locale = r.Locale;
            if (!r.Active) await users.SuspendAsync(user, "provisioned_inactive", ct);
        }
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync([user], ct))[0];
    }

    public async Task<ProvisionedUserContracts> ReplaceUserAsync(Guid id, ProvisionUserRequestContracts r, CancellationToken ct)
    {
        var user = await Visible(tracking: true).FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundExceptionDomain("User");
        var (department, title) = (user.Department, user.JobTitle);
        await ApplyAsync(user, r, ct);
        if (department != user.Department || title != user.JobTitle) users.RecordMove(user, department, title);
        if (r.Active && user.Status != UserStatusDomain.Active) await users.ReactivateAsync(user, ct);
        else if (!r.Active && user.Status == UserStatusDomain.Active) await users.SuspendAsync(user, "provisioning", ct);
        await db.SaveChangesAsync(ct);
        return (await ToDtosAsync([user], ct))[0];
    }

    public async Task DeleteUserAsync(Guid id, CancellationToken ct)
    {
        var user = await Visible(tracking: true).FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundExceptionDomain("User");
        if (user.AdminRole == AdminRoleDomain.TenantAdmin) throw new ConflictExceptionDomain("Tenant administrators cannot be deprovisioned by provisioning clients.");
        await users.DeprovisionAsync(user, "provisioning", ct);
    }

    public async Task<ProvisionedGroupPageContracts> QueryGroupsAsync(ProvisioningQueryContracts query, CancellationToken ct)
    {
        var q = db.Groups.AsNoTracking();
        foreach (var c in query.Conditions)
        {
            var v = c.Value ?? "";
            q = (c.Field, c.Operator) switch
            {
                (ProvisioningFieldContracts.Id, ProvisioningOperatorContracts.Eq) => Guid.TryParse(v, out var gid) ? q.Where(g => g.Id == gid) : q.Where(_ => false),
                (ProvisioningFieldContracts.DisplayName, ProvisioningOperatorContracts.Eq) => q.Where(g => EF.Functions.Like(g.Name.ToLower(), Escape(v).ToLower(), "\\")),
                (ProvisioningFieldContracts.DisplayName, ProvisioningOperatorContracts.Sw) => q.Where(g => EF.Functions.Like(g.Name.ToLower(), (Escape(v) + "%").ToLower(), "\\")),
                (ProvisioningFieldContracts.DisplayName, ProvisioningOperatorContracts.Co) => q.Where(g => EF.Functions.Like(g.Name.ToLower(), ("%" + Escape(v) + "%").ToLower(), "\\")),
                (ProvisioningFieldContracts.ExternalId, ProvisioningOperatorContracts.Eq) => q.Where(g => g.ExternalId == v),
                (ProvisioningFieldContracts.ExternalId, ProvisioningOperatorContracts.Pr) => q.Where(g => g.ExternalId != null),
                _ => throw new DomainValidationExceptionDomain($"Filtering groups on {c.Field} {c.Operator} is not supported."),
            };
        }
        var total = await q.CountAsync(ct);
        var page = await q.OrderBy(g => g.CreatedAt).ThenBy(g => g.Id)
            .Skip(Math.Max(query.StartIndex, 1) - 1).Take(Math.Clamp(query.Count, 0, MaxPageSize)).ToListAsync(ct);
        var result = new List<ProvisionedGroupContracts>(page.Count);
        foreach (var g in page) result.Add(await GroupDtoAsync(g, ct));
        return new ProvisionedGroupPageContracts(total, result);
    }

    public async Task<ProvisionedGroupContracts?> GetGroupAsync(Guid id, CancellationToken ct) =>
        await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct) is { } g ? await GroupDtoAsync(g, ct) : null;

    public async Task<ProvisionedGroupContracts> CreateGroupAsync(ProvisionGroupRequestContracts r, CancellationToken ct)
    {
        var name = ValidName(r.DisplayName);
        if (await db.Groups.AnyAsync(g => g.Name == name, ct)) throw new ConflictExceptionDomain("A group with that name exists.");
        var group = new Group { Name = name, ExternalId = r.ExternalId, Source = IdentitySourceDomain.Scim, SourceConnectorId = r.ConnectorId, CreatedAt = time.GetUtcNow() };
        db.Groups.Add(group);
        if (r.MemberIds is { } members) await SetMembersAsync(group.Id, members, ct);
        audit.Enqueue(new AuditEntryAuditing("provisioning.group.created") { TargetType = "group", TargetId = group.Id.ToString(), Data = new { group.Name } });
        await db.SaveChangesAsync(ct);
        return await GroupDtoAsync(group, ct);
    }

    public async Task<ProvisionedGroupContracts> ReplaceGroupAsync(Guid id, ProvisionGroupRequestContracts r, CancellationToken ct)
    {
        var group = await LoadGroupAsync(id, ct);
        var name = ValidName(r.DisplayName);
        if (name != group.Name && await db.Groups.AnyAsync(g => g.Id != id && g.Name == name, ct)) throw new ConflictExceptionDomain("A group with that name exists.");
        group.Name = name;
        group.ExternalId = r.ExternalId;
        if (r.MemberIds is { } members) await SetMembersAsync(id, members, ct);
        audit.Enqueue(new AuditEntryAuditing("provisioning.group.replaced") { TargetType = "group", TargetId = id.ToString(), Data = new { group.Name, members = r.MemberIds?.Count } });
        await db.SaveChangesAsync(ct);
        return await GroupDtoAsync(group, ct);
    }

    public async Task<ProvisionedGroupContracts> ChangeMembersAsync(Guid id, GroupMembersChangeContracts change, CancellationToken ct)
    {
        var group = await LoadGroupAsync(id, ct);
        var current = await db.GroupMemberships.Where(m => m.GroupId == id).Select(m => m.UserId).ToListAsync(ct);
        var target = current.Union(change.Add).Except(change.Remove).ToList();
        await SetMembersAsync(id, target, ct);
        audit.Enqueue(new AuditEntryAuditing("provisioning.group.members_changed")
        {
            TargetType = "group", TargetId = id.ToString(), Data = new { added = change.Add.Count, removed = change.Remove.Count },
        });
        await db.SaveChangesAsync(ct);
        return await GroupDtoAsync(group, ct);
    }

    public async Task DeleteGroupAsync(Guid id, CancellationToken ct)
    {
        var group = await LoadGroupAsync(id, ct);
        await db.RoleAssignments.Where(a => a.GroupId == id).ExecuteDeleteAsync(ct);
        db.Groups.Remove(group);
        audit.Enqueue(new AuditEntryAuditing("provisioning.group.deleted") { TargetType = "group", TargetId = id.ToString(), Data = new { group.Name } });
        await db.SaveChangesAsync(ct);
    }

    private IQueryable<User> Visible(bool tracking = false)
    {
        var q = db.Users.Where(u => u.Status != UserStatusDomain.Deprovisioned && !u.Pseudonymized);
        return tracking ? q : q.AsNoTracking();
    }

    private static IQueryable<User> Apply(IQueryable<User> q, ProvisioningConditionContracts c)
    {
        var v = c.Value ?? "";
        var upper = User.Normalize(v);
        var like = Escape(v);
        return (c.Field, c.Operator) switch
        {
            (ProvisioningFieldContracts.Id, ProvisioningOperatorContracts.Eq) => Guid.TryParse(v, out var id) ? q.Where(u => u.Id == id) : q.Where(_ => false),
            (ProvisioningFieldContracts.UserName, ProvisioningOperatorContracts.Eq) => q.Where(u => u.NormalizedUserName == upper),
            (ProvisioningFieldContracts.UserName, ProvisioningOperatorContracts.Ne) => q.Where(u => u.NormalizedUserName != upper),
            (ProvisioningFieldContracts.UserName, ProvisioningOperatorContracts.Sw) => q.Where(u => EF.Functions.Like(u.UserName.ToLower(), (like + "%").ToLower(), "\\")),
            (ProvisioningFieldContracts.UserName, ProvisioningOperatorContracts.Ew) => q.Where(u => EF.Functions.Like(u.UserName.ToLower(), ("%" + like).ToLower(), "\\")),
            (ProvisioningFieldContracts.UserName, ProvisioningOperatorContracts.Co) => q.Where(u => EF.Functions.Like(u.UserName.ToLower(), ("%" + like + "%").ToLower(), "\\")),
            (ProvisioningFieldContracts.Email, ProvisioningOperatorContracts.Eq) => q.Where(u => u.NormalizedEmail == upper),
            (ProvisioningFieldContracts.Email, ProvisioningOperatorContracts.Sw) => q.Where(u => u.Email != null && EF.Functions.Like(u.Email.ToLower(), (like + "%").ToLower(), "\\")),
            (ProvisioningFieldContracts.Email, ProvisioningOperatorContracts.Ew) => q.Where(u => u.Email != null && EF.Functions.Like(u.Email.ToLower(), ("%" + like).ToLower(), "\\")),
            (ProvisioningFieldContracts.Email, ProvisioningOperatorContracts.Co) => q.Where(u => u.Email != null && EF.Functions.Like(u.Email.ToLower(), ("%" + like + "%").ToLower(), "\\")),
            (ProvisioningFieldContracts.Email, ProvisioningOperatorContracts.Pr) => q.Where(u => u.Email != null),
            (ProvisioningFieldContracts.ExternalId, ProvisioningOperatorContracts.Eq) => q.Where(u => u.ExternalId == v),
            (ProvisioningFieldContracts.ExternalId, ProvisioningOperatorContracts.Pr) => q.Where(u => u.ExternalId != null),
            (ProvisioningFieldContracts.DisplayName, ProvisioningOperatorContracts.Eq) => q.Where(u => u.DisplayName != null && EF.Functions.Like(u.DisplayName.ToLower(), like.ToLower(), "\\")),
            (ProvisioningFieldContracts.DisplayName, ProvisioningOperatorContracts.Co) => q.Where(u => u.DisplayName != null && EF.Functions.Like(u.DisplayName.ToLower(), ("%" + like + "%").ToLower(), "\\")),
            (ProvisioningFieldContracts.GivenName, ProvisioningOperatorContracts.Eq) => q.Where(u => u.GivenName != null && EF.Functions.Like(u.GivenName.ToLower(), like.ToLower(), "\\")),
            (ProvisioningFieldContracts.FamilyName, ProvisioningOperatorContracts.Eq) => q.Where(u => u.FamilyName != null && EF.Functions.Like(u.FamilyName.ToLower(), like.ToLower(), "\\")),
            (ProvisioningFieldContracts.Active, ProvisioningOperatorContracts.Eq) => bool.TryParse(v, out var active)
                ? q.Where(u => active ? u.Status == UserStatusDomain.Active : u.Status != UserStatusDomain.Active)
                : throw new DomainValidationExceptionDomain("active must be compared with true or false."),
            _ => throw new DomainValidationExceptionDomain($"Filtering users on {c.Field} {c.Operator} is not supported."),
        };
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private async Task ApplyAsync(User user, ProvisionUserRequestContracts r, CancellationToken ct)
    {
        var userName = r.UserName.Trim();
        if (userName.Length == 0) throw new DomainValidationExceptionDomain("userName is required.");
        var normalizedName = User.Normalize(userName);
        var email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
        var normalizedEmail = email is null ? null : User.Normalize(email);
        if (email is not null && (email.IndexOf('@') <= 0 || email.Length > 256)) throw new DomainValidationExceptionDomain("Enter a valid e-mail address.");
        if (await db.Users.AnyAsync(u => u.Id != user.Id && (u.NormalizedUserName == normalizedName || (normalizedEmail != null && u.NormalizedEmail == normalizedEmail)), ct))
            throw new ConflictExceptionDomain("Another account uses this user name or e-mail.");

        if (normalizedEmail != user.NormalizedEmail) user.EmailConfirmed = email is not null; // asserted by the provisioning source
        user.UserName = userName;
        user.NormalizedUserName = normalizedName;
        user.Email = email;
        user.NormalizedEmail = normalizedEmail;
        user.DisplayName = r.DisplayName;
        user.GivenName = r.GivenName;
        user.FamilyName = r.FamilyName;
        user.Department = r.Department;
        user.JobTitle = r.JobTitle;
        user.PhoneNumber = r.PhoneNumber;
        user.Locale = r.Locale;
        user.ExternalId = r.ExternalId;
        audit.Enqueue(new AuditEntryAuditing("provisioning.user.updated") { TargetType = "user", TargetId = user.Id.ToString() });
    }

    private async Task SetMembersAsync(Guid groupId, IReadOnlyCollection<Guid> memberIds, CancellationToken ct)
    {
        var valid = await db.Users.Where(u => memberIds.Contains(u.Id) && u.Status != UserStatusDomain.Deprovisioned).Select(u => u.Id).ToListAsync(ct);
        var current = await db.GroupMemberships.Where(m => m.GroupId == groupId && m.Source != AssignmentSourceDomain.Directory).ToListAsync(ct);
        db.GroupMemberships.RemoveRange(current.Where(m => !valid.Contains(m.UserId)));
        var existing = current.Select(m => m.UserId).ToHashSet();
        foreach (var userId in valid.Where(id => !existing.Contains(id)))
            db.GroupMemberships.Add(new GroupMembership { GroupId = groupId, UserId = userId, AddedAt = time.GetUtcNow() });
    }

    private async Task<Group> LoadGroupAsync(Guid id, CancellationToken ct)
    {
        var group = await db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct) ?? throw new NotFoundExceptionDomain("Group");
        if (group.Source == IdentitySourceDomain.Ldap) throw new ConflictExceptionDomain("Directory-synchronised groups are managed by their LDAP connector.");
        return group;
    }

    private static string ValidName(string name) =>
        string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200 ? throw new DomainValidationExceptionDomain("displayName is required (max 200 characters).") : name.Trim();

    private async Task<List<ProvisionedUserContracts>> ToDtosAsync(List<User> list, CancellationToken ct)
    {
        var ids = list.Select(u => u.Id).ToList();
        var now = time.GetUtcNow();
        var memberships = await db.GroupMemberships.AsNoTracking().Where(m => ids.Contains(m.UserId) && (m.ExpiresAt == null || m.ExpiresAt > now))
            .Select(m => new { m.UserId, m.GroupId, m.Group!.Name }).ToListAsync(ct);
        return list.Select(u => new ProvisionedUserContracts(u.Id, u.UserName, u.Email, u.DisplayName, u.GivenName, u.FamilyName, u.Department, u.JobTitle, u.PhoneNumber,
                u.Locale, u.ExternalId, u.Status == UserStatusDomain.Active, u.CreatedAt, u.StatusChangedAt ?? u.CreatedAt,
                memberships.Where(m => m.UserId == u.Id).Select(m => new ProvisionedRefContracts(m.GroupId, m.Name)).ToList()))
            .ToList();
    }

    private async Task<ProvisionedGroupContracts> GroupDtoAsync(Group g, CancellationToken ct)
    {
        var members = await db.GroupMemberships.AsNoTracking().Where(m => m.GroupId == g.Id && m.User!.Status != UserStatusDomain.Deprovisioned)
            .Select(m => new ProvisionedRefContracts(m.UserId, m.User!.DisplayName ?? m.User.UserName)).ToListAsync(ct);
        return new ProvisionedGroupContracts(g.Id, g.Name, g.ExternalId, members, g.CreatedAt);
    }
}
