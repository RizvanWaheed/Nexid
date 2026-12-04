using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Contracts;

namespace Nexid.Authz.Groups.Application.Features.Grants;

/// <summary>POST <c>/v1/groups/{name}/grants</c>: Permit or deny the group's members an action at a scope.</summary>
public sealed record CreateGrantCommandGrants(string Group, GrantInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/groups/grants/{id}</c>.</summary>
public sealed record DeleteGrantCommandGrants(Guid Id) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/groups/grants?group=&amp;permission=</c>.</summary>
public sealed record ListGrantsQueryGrants(string? Group, string? Permission) : IQueryCqrs<IReadOnlyList<GrantViewContracts>>;
