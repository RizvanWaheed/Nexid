using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>GET <c>/api/admin/apps</c>: List applications.</summary>
public sealed record ListQueryApps : IQueryCqrs<List<AppListItemContracts>>;
