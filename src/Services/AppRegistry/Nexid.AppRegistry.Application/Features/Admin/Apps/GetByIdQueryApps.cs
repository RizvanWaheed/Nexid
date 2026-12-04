using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>GET <c>/api/admin/apps/{id:guid}</c>: Get application.</summary>
public sealed record GetByIdQueryApps(Guid Id) : IQueryCqrs<AppDetailViewContracts>;
