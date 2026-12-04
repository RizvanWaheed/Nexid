using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>GET <c>/api/admin/scim/clients</c>: List SCIM clients.</summary>
public sealed record ListQueryScimClients : IQueryCqrs<IReadOnlyList<ScimClientViewContracts>>;
