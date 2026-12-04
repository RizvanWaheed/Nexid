using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Groups.Application.Contracts;

public sealed record GroupInputContracts(string Name, string? DisplayName = null, string? Description = null, GroupKind Kind = GroupKind.Static, string? Rule = null);

public sealed record GroupViewContracts(string Name, string? DisplayName, string? Description, GroupKind Kind, string? Rule, GroupSource Source,
    string? ExternalId, int DirectMembers, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record MemberInputContracts(string Member, DateTimeOffset? ExpiresAt = null);

public sealed record MemberViewContracts(string Member, DateTimeOffset? ExpiresAt, string AddedBy, DateTimeOffset AddedAt, bool Active, IReadOnlyList<string>? Path = null);

public sealed record ReplaceMembersInputContracts(IReadOnlyList<string> Members);

public sealed record GrantInputContracts(string Permission, string? Scope = null, Effect Effect = Effect.Permit, DateTimeOffset? ExpiresAt = null, string? Reason = null);

public sealed record GrantViewContracts(Guid Id, string Group, string Permission, string Scope, Effect Effect, DateTimeOffset? ExpiresAt, string? Reason,
    string CreatedBy, DateTimeOffset CreatedAt, bool Active);

public sealed record SubjectGroupsViewContracts(string Subject, IReadOnlyList<GroupPath> Groups, long Revision);

/// <summary>
/// Bulk synchronisation from an identity source (POST <c>/v1/groups/sync</c>): groups are matched by
/// <see cref="SyncGroupContracts.ExternalId"/> (or name), created or updated, and their membership is replaced by the given list.
/// With <see cref="Prune"/>, groups of the same source that are not in the payload are deleted.
/// </summary>
public sealed record SyncRequestContracts(GroupSource Source, IReadOnlyList<SyncGroupContracts> Groups, bool Prune = false);

public sealed record SyncGroupContracts(string Name, string? ExternalId, string? DisplayName, string? Description, IReadOnlyList<string> Members);

public sealed record SyncResultContracts(int Created, int Updated, int Deleted, int MembersAdded, int MembersRemoved, long Revision);
