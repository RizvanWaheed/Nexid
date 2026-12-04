using Microsoft.EntityFrameworkCore;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

/// <summary>Existing assignments are not changed; list them with GET <c>/v1/rbac/sod/violations</c>.</summary>
public sealed class CreateSodCommandHandlerSod(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<CreateSodCommandSod, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateSodCommandSod command, CancellationToken ct)
    {
        var input = command.Input;
        if (!RbacValidationFeatures.IsSlug(input.Name)) throw new DomainValidationExceptionDomain("name must be a slug.");
        var roles = RbacValidationFeatures.Distinct(input.Roles);
        if (roles.Count < 2) throw new DomainValidationExceptionDomain("A constraint needs at least two roles.");
        if (input.MaxRoles < 1 || input.MaxRoles >= roles.Count) throw new DomainValidationExceptionDomain("maxRoles must be between 1 and the number of roles − 1.");
        Guid id = default;
        var (revision, _) = await writer.WriteAsync("sod.created", async _ =>
        {
            var known = await db.Roles.Select(r => r.Name).ToListAsync(ct);
            var missing = roles.Except(known).ToList();
            if (missing.Count > 0) throw new DomainValidationExceptionDomain($"Unknown roles: {string.Join(", ", missing)}.");
            if (await db.SodConstraints.AnyAsync(c => c.Name == input.Name, ct)) throw new ConflictExceptionDomain($"Constraint '{input.Name}' exists.");
            var c = new SodConstraint { Name = input.Name, Description = input.Description, Roles = roles.ToList(), MaxRoles = input.MaxRoles, CreatedAt = time.GetUtcNow() };
            db.SodConstraints.Add(c);
            id = c.Id;
            return (true, $"Created SoD {input.Name}: at most {input.MaxRoles} of [{string.Join(", ", roles)}]");
        }, ct);
        return OutcomeCqrs.Created($"/v1/rbac/sod/{id}", new { id, revision });
    }
}
