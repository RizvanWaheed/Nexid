using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/roles</c>: List roles of application.</summary>
public sealed record ListQueryAppRoles(Guid AppId) : IQueryCqrs<List<AppRoleViewContracts>>;
