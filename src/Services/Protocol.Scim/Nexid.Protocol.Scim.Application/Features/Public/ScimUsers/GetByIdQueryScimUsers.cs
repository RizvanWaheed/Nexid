using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>GET <c>/scim/v2/{tenant}/Users/{id}</c>: Get user.</summary>
public sealed record GetByIdQueryScimUsers(Guid Id) : IQueryCqrs<ProvisionedUserContracts>;
