using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>GET <c>/api/admin/groups/{id:guid}</c>: Get group.</summary>
public sealed record GetByIdQueryGroups(Guid Id) : IQueryCqrs<GroupDetailViewContracts>;
