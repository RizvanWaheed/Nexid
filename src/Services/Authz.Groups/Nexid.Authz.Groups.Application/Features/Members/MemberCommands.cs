using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Contracts;

namespace Nexid.Authz.Groups.Application.Features.Members;

/// <summary>POST <c>/v1/groups/{name}/members</c>: Add a user, client or group (nesting) to a static group.</summary>
public sealed record AddMemberCommandMembers(string Group, MemberInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/groups/{name}/members/{member}</c>.</summary>
public sealed record RemoveMemberCommandMembers(string Group, string Member) : ICommandCqrs<OutcomeCqrs>;

/// <summary>PUT <c>/v1/groups/{name}/members</c>: Replace the direct members (idempotent; for provisioning tools).</summary>
public sealed record ReplaceMembersCommandMembers(string Group, ReplaceMembersInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/groups/{name}/members?transitive=&amp;cursor=&amp;limit=</c>.</summary>
public sealed record ListMembersQueryMembers(string Group, bool Transitive, string? Cursor, int Limit) : IQueryCqrs<PageContracts<MemberViewContracts>>;
