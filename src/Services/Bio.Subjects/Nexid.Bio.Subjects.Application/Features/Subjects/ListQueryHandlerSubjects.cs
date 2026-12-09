using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="ListQuerySubjects"/>.</summary>
public sealed class ListQueryHandlerSubjects([FromKeyedServices(DataSourcesCqrs.Read)] ISubjectsDbContextAbstractions db) : IQueryHandlerCqrs<ListQuerySubjects, SubjectPageContracts>
{
    public async Task<SubjectPageContracts> HandleAsync(ListQuerySubjects query, CancellationToken ct)
    {
        var skip = Math.Max(0, query.Skip);
        var take = Math.Clamp(query.Take, 1, 200);
        var subjects = db.Subjects.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.ExternalId)) subjects = subjects.Where(s => s.ExternalId == query.ExternalId.Trim());
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            subjects = subjects.Where(s => s.ExternalId == term || (s.DisplayName != null && s.DisplayName.StartsWith(term)));
        }
        if (query.LinkedToUser is bool linked) subjects = linked ? subjects.Where(s => s.UserId != null) : subjects.Where(s => s.UserId == null);
        var total = await subjects.CountAsync(ct);
        var items = await subjects.OrderByDescending(s => s.CreatedAt).ThenBy(s => s.Id).Skip(skip).Take(take).ToListAsync(ct);
        return new SubjectPageContracts(items.Select(SubjectViewContracts.Of).ToList(), total, skip, take);
    }
}
