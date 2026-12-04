using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Directory.Application.Features.Admin.AdminAppRoleSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>Handles <see cref="UpdateCommandAppRoles"/> (PUT <c>/api/admin/apps/{appId:guid}/roles/{roleId:guid}</c>: Update role).</summary>
public sealed class UpdateCommandHandlerAppRoles(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandAppRoles, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandAppRoles command, CancellationToken ct)
    {
        var appId = command.AppId;
        var roleId = command.RoleId;
        var input = command.Input;
        Validate(input);
        var role = await db.AppRoles.FirstOrDefaultAsync(r => r.Id == roleId && r.ApplicationId == appId, ct) ?? throw new NotFoundExceptionDomain("Role");
        role.Name = input.Name.Trim();
        role.Description = input.Description;
        role.Requestable = input.Requestable;
        role.MaxDurationDays = input.MaxDurationDays;
        role.Privileged = input.Privileged;
        audit.Enqueue(new AuditEntryAuditing("admin.app.role_updated") { TargetType = "application", TargetId = appId.ToString(), Data = new { role.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
