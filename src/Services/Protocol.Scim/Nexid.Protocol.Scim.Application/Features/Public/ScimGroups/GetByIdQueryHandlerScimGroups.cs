using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>Handles <see cref="GetByIdQueryScimGroups"/> (GET <c>/scim/v2/{tenant}/Groups/{id}</c>: Get group).</summary>
public sealed class GetByIdQueryHandlerScimGroups(ScimResourceService svc) : IQueryHandlerCqrs<GetByIdQueryScimGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(GetByIdQueryScimGroups query, CancellationToken ct) => svc.GetGroupAsync(query.Id, ct);
}
