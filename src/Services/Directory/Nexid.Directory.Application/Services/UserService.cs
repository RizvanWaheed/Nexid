using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Services;

/// <summary>Identity lifecycle: joiner (create), mover (attribute changes), leaver (deprovision) and erasure.</summary>
public sealed class UserService(IDirectoryDbContextAbstractions db, LicenseGuardServices license, IEventPublisherMessaging events, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<User> CreateAsync(CreateUserRequestContracts r, CancellationToken ct)
    {
        var email = r.Email?.Trim();
        var userName = string.IsNullOrWhiteSpace(r.UserName) ? email : r.UserName.Trim();
        if (string.IsNullOrWhiteSpace(userName)) throw new DomainValidationExceptionDomain("A user name or e-mail is required.");
        if (email is not null && email.EndsWith("@external.invalid", StringComparison.OrdinalIgnoreCase)) email = null;
        if (email is not null && (email.IndexOf('@') <= 0 || email.Length > 256)) throw new DomainValidationExceptionDomain("Enter a valid e-mail address.");

        var normalizedName = User.Normalize(userName);
        var normalizedEmail = email is null ? null : User.Normalize(email);
        if (await db.Users.AnyAsync(u => u.NormalizedUserName == normalizedName || (normalizedEmail != null && u.NormalizedEmail == normalizedEmail), ct))
            throw new ConflictExceptionDomain("An account with this user name or e-mail already exists.");
        await license.EnsureCanActivateAsync(ct);

        var now = time.GetUtcNow();
        var user = new User
        {
            UserName = userName,
            NormalizedUserName = normalizedName,
            Email = email,
            NormalizedEmail = normalizedEmail,
            EmailConfirmed = r.EmailConfirmed && email is not null,
            DisplayName = r.DisplayName,
            GivenName = r.GivenName,
            FamilyName = r.FamilyName,
            Department = r.Department,
            JobTitle = r.JobTitle,
            Source = r.Source,
            SourceConnectorId = r.SourceConnectorId,
            ExternalId = r.ExternalId,
            AdminRole = r.AdminRole,
            CreatedAt = now,
            TermsAcceptedAt = r.TermsAccepted ? now : null,
            PrivacyPolicyVersion = r.PrivacyPolicyVersion,
        };
        db.Users.Add(user);
        if (r.DefaultGroupId is Guid groupId && await db.Groups.AnyAsync(g => g.Id == groupId, ct))
            db.GroupMemberships.Add(new GroupMembership { GroupId = groupId, UserId = user.Id });

        events.Enqueue(new UserRegisteredEvents(user.Id, user.Email, user.Source));
        audit.Enqueue(new AuditEntryAuditing("user.lifecycle.joined")
        {
            TargetType = "user", TargetId = user.Id.ToString(), Data = new { source = user.Source.ToString(), adminRole = user.AdminRole.ToString() },
        });
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task SuspendAsync(User user, string reason, CancellationToken ct)
    {
        if (user.Status == UserStatusDomain.Suspended) return;
        Transition(user, UserStatusDomain.Suspended, reason);
        await db.SaveChangesAsync(ct);
    }

    public async Task ReactivateAsync(User user, CancellationToken ct)
    {
        if (user.Status == UserStatusDomain.Active) return;
        if (user.Pseudonymized) throw new ConflictExceptionDomain("Erased identities cannot be reactivated.");
        await license.EnsureCanActivateAsync(ct);
        Transition(user, UserStatusDomain.Active, "reactivated");
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Leaver: disable sign-in everywhere (event) and strip all entitlements.</summary>
    public async Task DeprovisionAsync(User user, string reason, CancellationToken ct)
    {
        if (user.Status == UserStatusDomain.Deprovisioned) return;
        var memberships = await db.GroupMemberships.Where(m => m.UserId == user.Id).ExecuteDeleteAsync(ct);
        var assignments = await db.RoleAssignments.Where(a => a.UserId == user.Id).ExecuteDeleteAsync(ct);
        Transition(user, UserStatusDomain.Deprovisioned, reason, new { removedGroupMemberships = memberships, removedRoleAssignments = assignments });
        await db.SaveChangesAsync(ct);
    }

    public void RecordMove(User user, string? fromDepartment, string? fromTitle) =>
        audit.Enqueue(new AuditEntryAuditing("user.lifecycle.moved")
        {
            TargetType = "user", TargetId = user.Id.ToString(),
            Data = new { fromDepartment, toDepartment = user.Department, fromTitle, toTitle = user.JobTitle },
        });

    public void SetAdminRole(User user, AdminRoleDomain role)
    {
        if (user.AdminRole == role) return;
        user.AdminRole = role;
        events.Enqueue(new UserAdminRoleChangedEvents(user.Id, role) { TenantId = user.TenantId });
        audit.Enqueue(new AuditEntryAuditing("admin.user.privilege_changed") { TargetType = "user", TargetId = user.Id.ToString(), Data = new { adminRole = role.ToString() } });
    }

    /// <summary>LGPD erasure by pseudonymisation; every service deletes its own personal data on UserErased.</summary>
    public async Task EraseAsync(Guid userId, Guid? requestId, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || user.Pseudonymized) return;
        if (user.AdminRole == AdminRoleDomain.TenantAdmin && await db.Users.CountAsync(u => u.AdminRole == AdminRoleDomain.TenantAdmin && u.Status == UserStatusDomain.Active, ct) <= 1)
            throw new ConflictExceptionDomain("Assign another tenant administrator before erasing the last one.");

        await db.GroupMemberships.Where(m => m.UserId == userId).ExecuteDeleteAsync(ct);
        await db.RoleAssignments.Where(a => a.UserId == userId).ExecuteDeleteAsync(ct);
        var tombstone = $"erased-{user.Id:N}";
        user.UserName = tombstone;
        user.NormalizedUserName = User.Normalize(tombstone);
        user.Email = user.NormalizedEmail = user.PhoneNumber = null;
        user.EmailConfirmed = false;
        user.DisplayName = "Erased user";
        user.GivenName = user.FamilyName = user.Department = user.JobTitle = user.Locale = user.ExternalId = null;
        user.ManagerId = null;
        user.AdminRole = AdminRoleDomain.None;
        user.Pseudonymized = true;
        if (user.Status != UserStatusDomain.Deprovisioned) Transition(user, UserStatusDomain.Deprovisioned, "erasure");
        events.Enqueue(new UserErasedEvents(userId, requestId) { TenantId = user.TenantId });
        audit.Enqueue(new AuditEntryAuditing("privacy.subject.erased") { TenantId = user.TenantId, TargetType = "user", TargetId = userId.ToString(), Data = new { requestId } });
        await db.SaveChangesAsync(ct);
    }

    private void Transition(User user, UserStatusDomain status, string reason, object? extra = null)
    {
        user.Status = status;
        user.StatusChangedAt = time.GetUtcNow();
        events.Enqueue(new UserStatusChangedEvents(user.Id, status, reason) { TenantId = user.TenantId });
        audit.Enqueue(new AuditEntryAuditing($"user.lifecycle.{status.ToString().ToLowerInvariant()}")
        {
            TenantId = user.TenantId, TargetType = "user", TargetId = user.Id.ToString(), Data = new { reason, details = extra },
        });
    }
}
