using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>GET <c>/scim/v2/{tenant}/Groups/{id}</c>: Get group.</summary>
public sealed record GetByIdQueryScimGroups(Guid Id) : IQueryCqrs<ProvisionedGroupContracts>;
