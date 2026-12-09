using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/>.</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IBiometricDbContextAbstractions db, CurrentModalityService context)
    : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var subjects = await db.SubjectReplicas.AsNoTracking().Where(s => s.UserId == query.UserId && !s.IsDeleted).Select(s => s.SubjectId).ToListAsync(ct);
        var templates = await db.Templates.AsNoTracking().Where(t => subjects.Contains(t.SubjectId))
            .Select(t => new { t.Id, position = t.Position.ToString(), source = t.Source.ToString(), t.Algorithm, quality = t.QualityScore, t.CreatedAt })
            .ToListAsync(ct);
        return new { modality = context.Route.Slug, note = "Templates are encrypted feature vectors; images are never stored.", templates };
    }
}
