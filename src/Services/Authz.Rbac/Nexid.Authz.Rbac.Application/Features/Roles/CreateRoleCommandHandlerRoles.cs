using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

public sealed class CreateRoleCommandHandlerRoles(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<CreateRoleCommandRoles, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateRoleCommandRoles command, CancellationToken ct)
    {
        var input = command.Input;
        RbacValidationFeatures.Role(input);
        var (revision, _) = await writer.WriteAsync("role.created", async _ =>
        {
            var roles = await db.Roles.ToListAsync(ct);
            if (roles.Any(r => r.Name == input.Name)) throw new ConflictExceptionDomain($"Role '{input.Name}' exists.");
            var inherits = RbacValidationFeatures.Distinct(input.Inherits);
            var missing = inherits.Where(p => roles.All(r => r.Name != p)).ToList();
            if (missing.Count > 0) throw new DomainValidationExceptionDomain($"Unknown inherited roles: {string.Join(", ", missing)}.");
            RoleGraph.EnsureAcyclic(roles, input.Name, inherits);
            var now = time.GetUtcNow();
            db.Roles.Add(new Role
            {
                Name = input.Name,
                DisplayName = input.DisplayName?.Trim(),
                Description = input.Description?.Trim(),
                Permissions = RbacValidationFeatures.Distinct(input.Permissions).ToList(),
                Inherits = inherits.ToList(),
                AssignableScope = RbacValidationFeatures.Scope(input.AssignableScope),
                CreatedAt = now,
                UpdatedAt = now,
            });
            return (true, $"Created role {input.Name} with {input.Permissions?.Count ?? 0} permissions");
        }, ct);
        return OutcomeCqrs.Created($"/v1/rbac/roles/{input.Name}", new WriteResultContracts(revision));
    }
}
