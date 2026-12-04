using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.DirectoryViews;

/// <summary>Handles <see cref="GetQueryDirectoryViews"/> (GET <c>/internal/directory-view</c>: Get directory view).</summary>
public sealed class GetQueryHandlerDirectoryViews(DirectoryViewService views) : IQueryHandlerCqrs<GetQueryDirectoryViews, DirectoryViewContracts>
{
    public Task<DirectoryViewContracts> HandleAsync(GetQueryDirectoryViews query, CancellationToken ct)
    {
        var applicationId = query.ApplicationId;
        var assignedOnly = query.AssignedOnly;
        return views.GetAsync(applicationId, assignedOnly ?? false, ct);
    }
}
