using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/>.</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] ISubjectsDbContextAbstractions db)
    : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == query.UserId, ct);
        return new { subject = subject is null ? null : SubjectViewContracts.Of(subject) };
    }
}
