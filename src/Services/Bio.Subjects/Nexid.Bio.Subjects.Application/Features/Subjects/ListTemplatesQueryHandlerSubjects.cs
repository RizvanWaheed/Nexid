using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Domain;
using Nexid.Common.Cqrs;
using Nexid.Common.Deployment;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="ListTemplatesQuerySubjects"/>. A modality that is not deployed or does not answer is reported unavailable.</summary>
public sealed class ListTemplatesQueryHandlerSubjects([FromKeyedServices(DataSourcesCqrs.Read)] ISubjectsDbContextAbstractions db, IInternalJsonClientClientContracts client,
    DeployedModulesDeployment modules, ILogger<ListTemplatesQueryHandlerSubjects> logger) : IQueryHandlerCqrs<ListTemplatesQuerySubjects, IReadOnlyList<ModalityTemplatesContracts>>
{
    public async Task<IReadOnlyList<ModalityTemplatesContracts>> HandleAsync(ListTemplatesQuerySubjects query, CancellationToken ct)
    {
        if (!await db.Subjects.AsNoTracking().AnyAsync(s => s.Id == query.Id, ct)) throw new NotFoundExceptionDomain("Subject");
        var tasks = ModalityRoutesDomain.All.Select(async route =>
        {
            if (!modules.IsDeployed(route.ServiceName)) return new ModalityTemplatesContracts(route.Slug, route.ServiceName, false, null);
            try
            {
                var templates = await client.GetAsync(route.ServiceName, $"internal/biometrics/{route.Slug}/subjects/{query.Id}/templates", ct);
                return new ModalityTemplatesContracts(route.Slug, route.ServiceName, true, templates);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or ModuleNotDeployedExceptionDeployment)
            {
                logger.LogWarning(ex, "Templates of subject {SubjectId} could not be read from {Service}", query.Id, route.ServiceName);
                return new ModalityTemplatesContracts(route.Slug, route.ServiceName, false, null);
            }
        });
        return await Task.WhenAll(tasks);
    }
}
