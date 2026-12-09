using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Templates;

/// <summary>Handles <see cref="ListQueryTemplates"/>.</summary>
public sealed class ListQueryHandlerTemplates([FromKeyedServices(DataSourcesCqrs.Read)] IBiometricDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryTemplates, IReadOnlyList<TemplateSummaryContracts>>
{
    public async Task<IReadOnlyList<TemplateSummaryContracts>> HandleAsync(ListQueryTemplates query, CancellationToken ct) =>
        await db.Templates.AsNoTracking().Where(t => t.SubjectId == query.SubjectId).OrderBy(t => t.CreatedAt)
            .Select(t => new TemplateSummaryContracts(t.Id, t.SubjectId, t.Modality, t.Position, t.Source, t.Algorithm, t.QualityScore, t.CreatedAt))
            .ToListAsync(ct);
}
