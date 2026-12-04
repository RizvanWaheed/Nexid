using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

public sealed class UpdateRoleCommandHandlerRoles(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<UpdateRoleCommandRoles, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateRoleCommandRoles command, CancellationToken ct)
    {
        var input = command.Input with { Name = command.Name };
        RbacValidationFeatures.Role(input);
        var (revision, _) = await writer.WriteAsync("role.updated", async _ =>
        {
            var roles = await db.Roles.ToListAsync(ct);
            var role = roles.SingleOrDefault(r => r.Name == command.Name) ?? throw new NotFoundExceptionDomain($"Role '{command.Name}'");
            var inherits = RbacValidationFeatures.Distinct(input.Inherits);
            var missing = inherits.Where(p => roles.All(r => r.Name != p)).ToList();
            if (missing.Count > 0) throw new DomainValidationExceptionDomain($"Unknown inherited roles: {string.Join(", ", missing)}.");
            RoleGraph.EnsureAcyclic(roles, role.Name, inherits);

            var scope = RbacValidationFeatures.Scope(input.AssignableScope);
            if (scope != role.AssignableScope)
            {
                var outside = await db.Assignments.Where(a => a.Role == role.Name).Select(a => a.Scope).ToListAsync(ct);
                if (outside.Any(s => !RbacEvaluator.ScopeCovers(scope, s)))
                    throw new ConflictExceptionDomain($"Assignments of '{role.Name}' exist outside {scope}; revoke them first.");
            }
            var before = role.Permissions.ToHashSet(StringComparer.Ordinal);
            role.DisplayName = input.DisplayName?.Trim();
            role.Description = input.Description?.Trim();
            role.Permissions = RbacValidationFeatures.Distinct(input.Permissions).ToList();
            role.Inherits = inherits.ToList();
            role.AssignableScope = scope;
            role.UpdatedAt = time.GetUtcNow();
            var added = role.Permissions.Where(p => !before.Contains(p)).ToList();
            var removed = before.Where(p => !role.Permissions.Contains(p)).ToList();
            return (true, $"Updated role {role.Name}: +[{string.Join(", ", added)}] -[{string.Join(", ", removed)}], inherits [{string.Join(", ", inherits)}]");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
