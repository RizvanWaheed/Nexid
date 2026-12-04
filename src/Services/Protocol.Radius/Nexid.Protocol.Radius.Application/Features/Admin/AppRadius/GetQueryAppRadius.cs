using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/radius</c>: Get RADIUS settings.</summary>
public sealed record GetQueryAppRadius(Guid AppId) : IQueryCqrs<RadiusServerInfoContracts>;
