using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>Handles <see cref="GetByIdQueryScimUsers"/> (GET <c>/scim/v2/{tenant}/Users/{id}</c>: Get user).</summary>
public sealed class GetByIdQueryHandlerScimUsers(ScimResourceService svc) : IQueryHandlerCqrs<GetByIdQueryScimUsers, ProvisionedUserContracts>
{
    public Task<ProvisionedUserContracts> HandleAsync(GetByIdQueryScimUsers query, CancellationToken ct) => svc.GetUserAsync(query.Id, ct);
}
