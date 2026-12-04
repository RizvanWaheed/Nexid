using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

public sealed class DeleteRoleCommandHandlerRoles(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteRoleCommandRoles, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteRoleCommandRoles command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("role.deleted", async _ =>
        {
            var roles = await db.Roles.ToListAsync(ct);
            var role = roles.SingleOrDefault(r => r.Name == command.Name) ?? throw new NotFoundExceptionDomain($"Role '{command.Name}'");
            var inheritors = roles.Where(r => r.Inherits.Contains(role.Name)).Select(r => r.Name).ToList();
            if (inheritors.Count > 0)
                throw new ConflictExceptionDomain($"Roles {string.Join(", ", inheritors)} inherit '{role.Name}'; remove the inheritance first.", "role_inherited");
            var assignments = await db.Assignments.Where(a => a.Role == role.Name).ToListAsync(ct);
            if (assignments.Count > 0 && !command.Force)
                throw new ConflictExceptionDomain($"'{role.Name}' has {assignments.Count} assignments; revoke them or delete with force=true.", "role_assigned");
            db.Assignments.RemoveRange(assignments);
            db.Roles.Remove(role);
            return (true, $"Deleted role {role.Name}" + (assignments.Count > 0 ? $" and {assignments.Count} assignments" : ""));
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
