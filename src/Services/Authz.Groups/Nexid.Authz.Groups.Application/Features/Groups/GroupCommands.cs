using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Contracts;

namespace Nexid.Authz.Groups.Application.Features.Groups;

/// <summary>POST <c>/v1/groups</c>: Create a static or dynamic group.</summary>
public sealed record CreateGroupCommandGroups(GroupInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>PUT <c>/v1/groups/{name}</c>: Update a group's display name, description and rule (name and kind are fixed).</summary>
public sealed record UpdateGroupCommandGroups(string Name, GroupInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/groups/{name}</c>: Delete a group with its memberships (in both directions) and grants.</summary>
public sealed record DeleteGroupCommandGroups(string Name) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/groups/{name}</c>.</summary>
public sealed record GetGroupQueryGroups(string Name) : IQueryCqrs<GroupViewContracts?>;

/// <summary>GET <c>/v1/groups?search=&amp;cursor=&amp;limit=</c>.</summary>
public sealed record ListGroupsQueryGroups(string? Search, string? Cursor, int Limit) : IQueryCqrs<Nexid.Authz.Contracts.PageContracts<GroupViewContracts>>;
