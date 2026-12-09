using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="GetQuerySubjects"/>.</summary>
public sealed class GetQueryHandlerSubjects([FromKeyedServices(DataSourcesCqrs.Read)] ISubjectsDbContextAbstractions db) : IQueryHandlerCqrs<GetQuerySubjects, SubjectViewContracts>
{
    public async Task<SubjectViewContracts> HandleAsync(GetQuerySubjects query, CancellationToken ct) =>
        SubjectViewContracts.Of(await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == query.Id, ct) ?? throw new NotFoundExceptionDomain("Subject"));
}
