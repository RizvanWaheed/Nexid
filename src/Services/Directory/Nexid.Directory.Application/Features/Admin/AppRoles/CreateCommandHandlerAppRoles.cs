using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Directory.Application.Features.Admin.AdminAppRoleSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>Handles <see cref="CreateCommandAppRoles"/> (POST <c>/api/admin/apps/{appId:guid}/roles</c>: Add role to app).</summary>
public sealed class CreateCommandHandlerAppRoles(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<CreateCommandAppRoles, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandAppRoles command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        Validate(input);
        if (!await db.Applications.AnyAsync(a => a.Id == appId, ct)) throw new NotFoundExceptionDomain("Application");
        if (await db.AppRoles.AnyAsync(r => r.ApplicationId == appId && r.Name == input.Name.Trim(), ct)) throw new ConflictExceptionDomain("The role already exists.");
        var role = new AppRole
        {
            ApplicationId = appId, Name = input.Name.Trim(), Description = input.Description, Requestable = input.Requestable,
            MaxDurationDays = input.MaxDurationDays, Privileged = input.Privileged,
        };
        db.AppRoles.Add(role);
        audit.Enqueue(new AuditEntryAuditing("admin.app.role_created") { TargetType = "application", TargetId = appId.ToString(), Data = new { role.Name, role.Privileged } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/apps/{appId}/roles/{role.Id}", new { role.Id });
    }
}
