using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="UpdateCommandUsers"/> (PUT <c>/api/admin/users/{id:guid}</c>: Update user).</summary>
public sealed class UpdateCommandHandlerUsers(ICurrentUserSecurity me, IDirectoryDbContextAbstractions db, UserService users, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("User");
        if (u.Pseudonymized) throw new ConflictExceptionDomain("Erased identities cannot be edited.");
        if (u.Id == me.UserId && input.AdminRole != u.AdminRole) throw new ForbiddenExceptionDomain("You cannot change your own administrative role.");
        if (u.AdminRole == AdminRoleDomain.TenantAdmin && input.AdminRole != AdminRoleDomain.TenantAdmin
            && await db.Users.CountAsync(x => x.AdminRole == AdminRoleDomain.TenantAdmin && x.Status == UserStatusDomain.Active, ct) <= 1)
            throw new ConflictExceptionDomain("At least one tenant administrator is required.");
        if (input.ManagerId == u.Id) throw new DomainValidationExceptionDomain("A user cannot manage themselves.");

        var (fromDept, fromTitle) = (u.Department, u.JobTitle);
        if (u.Source != IdentitySourceDomain.Ldap)
        {
            u.DisplayName = input.DisplayName;
            u.GivenName = input.GivenName;
            u.FamilyName = input.FamilyName;
            u.Department = input.Department;
            u.JobTitle = input.JobTitle;
            u.EmailConfirmed = input.EmailConfirmed && u.Email is not null;
        }
        u.PhoneNumber = input.PhoneNumber;
        u.ManagerId = input.ManagerId;
        users.SetAdminRole(u, input.AdminRole);
        if (fromDept != u.Department || fromTitle != u.JobTitle) users.RecordMove(u, fromDept, fromTitle);
        audit.Enqueue(new AuditEntryAuditing("admin.user.updated") { TargetType = "user", TargetId = u.Id.ToString() });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
