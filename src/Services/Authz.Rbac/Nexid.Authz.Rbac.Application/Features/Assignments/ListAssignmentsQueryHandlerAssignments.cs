using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Assignments;

/// <summary><c>scope</c> returns the assignments that cover it (at the scope or an ancestor).</summary>
public sealed class ListAssignmentsQueryHandlerAssignments([FromKeyedServices(DataSourcesCqrs.Read)] IRbacDbContextAbstractions db, TimeProvider time)
    : IQueryHandlerCqrs<ListAssignmentsQueryAssignments, PageContracts<AssignmentViewContracts>>
{
    public async Task<PageContracts<AssignmentViewContracts>> HandleAsync(ListAssignmentsQueryAssignments query, CancellationToken ct)
    {
        var limit = Math.Clamp(query.Limit <= 0 ? 100 : query.Limit, 1, 500);
        var offset = OffsetCursorContracts.Decode(query.Cursor);
        var now = time.GetUtcNow();
        var q = db.Assignments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Subject))
        {
            var subject = RbacValidationFeatures.Subject(query.Subject).ToString();
            q = q.Where(a => a.Subject == subject);
        }
        if (!string.IsNullOrWhiteSpace(query.Role)) q = q.Where(a => a.Role == query.Role);
        if (!string.IsNullOrWhiteSpace(query.Scope))
        {
            var covering = ResourceScopeContracts.Ancestors(RbacValidationFeatures.Scope(query.Scope)).ToList();
            q = q.Where(a => covering.Contains(a.Scope));
        }
        if (!query.IncludeExpired) q = q.Where(a => a.ExpiresAt == null || a.ExpiresAt > now);
        var rows = await q.OrderBy(a => a.Subject).ThenBy(a => a.Role).ThenBy(a => a.Scope).ThenBy(a => a.CreatedAt)
            .Skip(offset).Take(limit + 1).ToListAsync(ct);
        var page = rows.Take(limit).Select(a => new AssignmentViewContracts(a.Id, a.Subject, a.Role, a.Scope, a.ExpiresAt, a.Reason, a.CreatedBy,
            a.CreatedAt, a.IsActive(now))).ToList();
        return new PageContracts<AssignmentViewContracts>(page, OffsetCursorContracts.Next(offset, page.Count, rows.Count > limit));
    }
}
