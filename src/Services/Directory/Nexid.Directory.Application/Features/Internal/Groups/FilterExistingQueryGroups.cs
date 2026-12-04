using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Groups;

/// <summary>POST <c>/internal/groups/existing</c>: Filter existing group ids.</summary>
public sealed record FilterExistingQueryGroups(GroupIdsRequestContracts Request) : IQueryCqrs<List<Guid>>;
