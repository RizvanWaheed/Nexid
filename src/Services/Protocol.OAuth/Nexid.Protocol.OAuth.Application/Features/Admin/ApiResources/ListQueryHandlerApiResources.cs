using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>Handles <see cref="ListQueryApiResources"/> (GET <c>/api/admin/api-resources</c>: List API resources (RFC 8707) of the organisation and of the installation).</summary>
public sealed class ListQueryHandlerApiResources(ApiResourceService resources) : IQueryHandlerCqrs<ListQueryApiResources, IReadOnlyList<ApiResourceViewContracts>>
{
    public async Task<IReadOnlyList<ApiResourceViewContracts>> HandleAsync(ListQueryApiResources query, CancellationToken ct)
    {
        return await resources.ListAsync(ct);
    }
}
