using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Application.Features.Members;
using Nexid.Authz.Groups.Application.Services;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Sync;

/// <summary>
/// One transaction for the whole payload: groups are matched by external id, then by name; a local group with the same
/// name is never taken over. Nested members (<c>group:…</c>) must be in the payload or already exist.
/// </summary>
public sealed class SyncCommandHandlerSync(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time, IOptions<GroupsOptionsServices> options)
    : ICommandHandlerCqrs<SyncCommandSync, SyncResultContracts>
{
    public async Task<SyncResultContracts> HandleAsync(SyncCommandSync command, CancellationToken ct)
    {
        var request = command.Request;
        if (request.Source == GroupSource.Local) throw GroupsValidationFeatures.Invalid("source", "Use nexid or external; local groups are managed with the group API.");
        if (request.Groups.Count > 5000) throw GroupsValidationFeatures.Invalid("groups", "At most 5000 groups per sync call.");
        foreach (var g in request.Groups)
        {
            if (!GroupsValidationFeatures.IsSlug(g.Name)) throw GroupsValidationFeatures.Invalid("groups", $"'{g.Name}' is not a valid group name.");
            if (g.Members.Count > options.Value.MaxMembersPerWrite) throw GroupsValidationFeatures.Invalid("groups", $"group {g.Name} has more than {options.Value.MaxMembersPerWrite} members.");
        }
        if (request.Groups.GroupBy(g => g.Name).Any(x => x.Count() > 1)) throw GroupsValidationFeatures.Invalid("groups", "Group names must be unique in the payload.");

        var (revision, counts) = await writer.WriteAsync("groups.synced", async _ =>
        {
            var now = time.GetUtcNow();
            var existing = await db.Groups.ToListAsync(ct);
            int created = 0, updated = 0, deleted = 0, added = 0, removed = 0;
            foreach (var input in request.Groups)
            {
                var group = existing.FirstOrDefault(g => g.Source == request.Source && input.ExternalId != null && g.ExternalId == input.ExternalId)
                            ?? existing.FirstOrDefault(g => g.Name == input.Name);
                if (group is null)
                {
                    group = new Group { Name = input.Name, Kind = GroupKind.Static, Source = request.Source, CreatedAt = now };
                    db.Groups.Add(group);
                    existing.Add(group);
                    created++;
                }
                else if (group.Source != request.Source)
                {
                    throw new ConflictExceptionDomain($"group:{group.Name} is managed by {group.Source}; rename one of them.", "group_conflict");
                }
                else
                {
                    updated++;
                }
                group.Name = input.Name;
                group.ExternalId = input.ExternalId;
                group.DisplayName = input.DisplayName?.Trim();
                group.Description = input.Description?.Trim();
                group.UpdatedAt = now;
            }
            await db.SaveChangesAsync(ct);

            foreach (var input in request.Groups)
            {
                var wanted = input.Members.Select(m => GroupsValidationFeatures.Member(m).ToString()).ToHashSet(StringComparer.Ordinal);
                var (a, r) = await MembershipSyncMembers.ApplyAsync(db, existing, input.Name, wanted, caller.Id, now, ct);
                added += a;
                removed += r;
                await db.SaveChangesAsync(ct);
            }

            if (request.Prune)
            {
                var keep = request.Groups.Select(g => g.Name).ToHashSet(StringComparer.Ordinal);
                foreach (var stale in existing.Where(g => g.Source == request.Source && !keep.Contains(g.Name)).ToList())
                {
                    var asMember = "group:" + stale.Name;
                    await db.Memberships.Where(m => m.Group == stale.Name || m.Member == asMember).ExecuteDeleteAsync(ct);
                    await db.Grants.Where(g => g.Group == stale.Name).ExecuteDeleteAsync(ct);
                    db.Groups.Remove(stale);
                    deleted++;
                }
            }
            return ((created, updated, deleted, added, removed),
                $"Sync from {request.Source}: {created} created, {updated} updated, {deleted} deleted, +{added}/-{removed} members");
        }, ct);
        return new SyncResultContracts(counts.created, counts.updated, counts.deleted, counts.added, counts.removed, revision);
    }
}
