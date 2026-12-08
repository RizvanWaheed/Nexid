using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="LookupQuerySubjects"/>.</summary>
public sealed class LookupQueryHandlerSubjects([FromKeyedServices(DataSourcesCqrs.Read)] ISubjectsDbContextAbstractions db) : IQueryHandlerCqrs<LookupQuerySubjects, SubjectViewContracts>
{
    public async Task<SubjectViewContracts> HandleAsync(LookupQuerySubjects query, CancellationToken ct)
    {
        var externalId = query.ExternalId?.Trim() ?? string.Empty;
        if (externalId.Length == 0) throw new DomainValidationExceptionDomain("An external id is required.");
        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.ExternalId == externalId, ct) ?? throw new NotFoundExceptionDomain("Subject");
        return SubjectViewContracts.Of(subject);
    }
}
