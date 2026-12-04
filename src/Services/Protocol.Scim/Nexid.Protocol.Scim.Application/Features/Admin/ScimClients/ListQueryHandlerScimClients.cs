using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>Handles <see cref="ListQueryScimClients"/> (GET <c>/api/admin/scim/clients</c>: List SCIM clients).</summary>
public sealed class ListQueryHandlerScimClients(IOptions<NexidOptions> o, ScimClientService svc) : IQueryHandlerCqrs<ListQueryScimClients, IReadOnlyList<ScimClientViewContracts>>
{
    public Task<IReadOnlyList<ScimClientViewContracts>> HandleAsync(ListQueryScimClients query, CancellationToken ct)
    {
        return svc.ListAsync(o.Value.PublicOriginUri, ct);
    }
}
