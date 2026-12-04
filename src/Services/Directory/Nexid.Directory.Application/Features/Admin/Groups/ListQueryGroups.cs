using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>GET <c>/api/admin/groups</c>: List groups.</summary>
public sealed record ListQueryGroups(string? Search) : IQueryCqrs<List<GroupListItemContracts>>;
