using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Assignments;

/// <summary>
/// Validates the role and scope (within the role's assignable scope), rejects duplicates and enforces static separation
/// of duty over the subject's assignments and, for users, those of its groups.
/// </summary>
public sealed class AssignRoleCommandHandlerAssignments(IRbacDbContextAbstractions db, IRevisionWriterPersistence writer, ISubjectFactsClientContracts facts, ICallerSecurity caller,
    TimeProvider time, ILogger<AssignRoleCommandHandlerAssignments> logger) : ICommandHandlerCqrs<AssignRoleCommandAssignments, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AssignRoleCommandAssignments command, CancellationToken ct)
    {
        var input = command.Input;
        var subject = RbacValidationFeatures.Subject(input.Subject);
        var scope = RbacValidationFeatures.Scope(input.Scope);
        var now = time.GetUtcNow();
        if (input.ExpiresAt is { } expires && expires <= now) throw new DomainValidationExceptionDomain("expiresAt must be in the future.");
        if (input.Reason?.Length > 500) throw new DomainValidationExceptionDomain("reason is limited to 500 characters.");

        var subjects = new List<string> { subject.ToString() };
        if (subject.Type != SubjectKey.Group)
        {
            try
            {
                subjects.AddRange((await facts.GroupsOfAsync(subject, null, ct)).Select(g => $"{SubjectKey.Group}:{g}"));
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Separation of duty for {Subject} checked without group assignments (Groups unavailable)", subject);
            }
        }

        Guid id = default;
        var (revision, _) = await writer.WriteAsync("assignment.created", async _ =>
        {
            var roles = await db.Roles.AsNoTracking().ToListAsync(ct);
            var graph = new RoleGraph(roles, 0);
            var role = graph.Find(input.Role) ?? throw new NotFoundExceptionDomain($"Role '{input.Role}'");
            if (!RbacEvaluator.ScopeCovers(role.AssignableScope, scope))
                throw new DomainValidationExceptionDomain($"'{role.Name}' can only be assigned at or below {role.AssignableScope}.");
            var current = await db.Assignments.Where(a => subjects.Contains(a.Subject)).ToListAsync(ct);
            if (current.Any(a => a.Subject == subject.ToString() && a.Role == role.Name && a.Scope == scope && a.IsActive(now)))
                throw new ConflictExceptionDomain($"{subject} already holds {role.Name} at {scope}.", "already_assigned");
            var violations = RbacEvaluator.SodViolations(graph, await db.SodConstraints.AsNoTracking().ToListAsync(ct), current, role.Name, scope, now);
            if (violations.Count > 0)
                throw new ConflictExceptionDomain($"Separation of duty: {string.Join("; ", violations)}.", "sod_violation");

            var assignment = new RoleAssignment
            {
                Subject = subject.ToString(),
                Role = role.Name,
                Scope = scope,
                ExpiresAt = input.ExpiresAt,
                Reason = input.Reason?.Trim(),
                CreatedBy = caller.Id,
                CreatedAt = now,
            };
            db.Assignments.Add(assignment);
            id = assignment.Id;
            return (true, $"Assigned {role.Name} to {subject} at {scope}" + (input.ExpiresAt is { } e ? $" until {e:O}" : ""));
        }, ct);
        return OutcomeCqrs.Created($"/v1/rbac/assignments/{id}", new { id, revision });
    }
}
