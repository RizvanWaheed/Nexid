using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Services;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Members;

/// <summary>Computes the difference with the current direct members and applies only the changes.</summary>
public sealed class ReplaceMembersCommandHandlerMembers(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time, IOptions<GroupsOptionsServices> options)
    : ICommandHandlerCqrs<ReplaceMembersCommandMembers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ReplaceMembersCommandMembers command, CancellationToken ct)
    {
        if (command.Input.Members.Count > options.Value.MaxMembersPerWrite)
            throw GroupsValidationFeatures.Invalid("members", $"At most {options.Value.MaxMembersPerWrite} members per call.");
        var wanted = command.Input.Members.Select(m => GroupsValidationFeatures.Member(m).ToString()).ToHashSet(StringComparer.Ordinal);
        var (revision, _) = await writer.WriteAsync("members.replaced", async _ =>
        {
            var groups = await db.Groups.AsNoTracking().ToListAsync(ct);
            var group = groups.SingleOrDefault(g => g.Name == command.Group) ?? throw new NotFoundExceptionDomain($"group:{command.Group}");
            GroupsValidationFeatures.Writable(group);
            if (group.Kind == GroupKind.Dynamic) throw new ConflictExceptionDomain("Dynamic groups have no explicit members.", "dynamic_group");
            var (added, removed) = await MembershipSyncMembers.ApplyAsync(db, groups, group.Name, wanted, caller.Id, time.GetUtcNow(), ct);
            return (true, $"Replaced members of group {group.Name}: +{added} -{removed}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}

internal static class MembershipSyncMembers
{
    /// <summary>Makes the direct members of <paramref name="group"/> exactly <paramref name="wanted"/> (nested groups must exist, no cycles).</summary>
    public static async Task<(int Added, int Removed)> ApplyAsync(IGroupsDbContextAbstractions db, IReadOnlyCollection<Group> groups, string group,
        IReadOnlySet<string> wanted, string actor, DateTimeOffset now, CancellationToken ct)
    {
        var current = await db.Memberships.Where(m => m.Group == group).ToListAsync(ct);
        var have = current.Select(m => m.Member).ToHashSet(StringComparer.Ordinal);
        var toAdd = wanted.Where(m => !have.Contains(m)).ToList();
        var nested = toAdd.Where(m => m.StartsWith("group:", StringComparison.Ordinal)).Select(m => m[6..]).ToList();
        if (nested.Count > 0)
        {
            var missing = nested.Where(n => groups.All(g => g.Name != n)).ToList();
            if (missing.Count > 0) throw new NotFoundExceptionDomain($"Groups {string.Join(", ", missing)}");
            var edges = await db.Memberships.AsNoTracking().Where(m => m.Member.StartsWith("group:")).ToListAsync(ct);
            var graph = new GroupGraph(groups, edges, [], 0);
            foreach (var child in nested) graph.EnsureNoCycle(group, child);
        }
        foreach (var m in toAdd) db.Memberships.Add(new Membership { Group = group, Member = m, AddedBy = actor, AddedAt = now });
        var toRemove = current.Where(m => !wanted.Contains(m.Member)).ToList();
        db.Memberships.RemoveRange(toRemove);
        return (toAdd.Count, toRemove.Count);
    }
}
