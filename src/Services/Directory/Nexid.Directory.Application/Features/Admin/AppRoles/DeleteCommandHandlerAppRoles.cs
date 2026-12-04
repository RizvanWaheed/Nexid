using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>Handles <see cref="DeleteCommandAppRoles"/> (DELETE <c>/api/admin/apps/{appId:guid}/roles/{roleId:guid}</c>: Remove role from app).</summary>
public sealed class DeleteCommandHandlerAppRoles(IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandAppRoles, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandAppRoles command, CancellationToken ct)
    {
        var appId = command.AppId;
        var roleId = command.RoleId;
        var role = await db.AppRoles.FirstOrDefaultAsync(r => r.Id == roleId && r.ApplicationId == appId, ct) ?? throw new NotFoundExceptionDomain("Role");
        db.AppRoles.Remove(role);
        audit.Enqueue(new AuditEntryAuditing("admin.app.role_deleted") { TargetType = "application", TargetId = appId.ToString(), Data = new { role.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
