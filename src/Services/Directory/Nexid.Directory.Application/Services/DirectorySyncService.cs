using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Services;

/// <summary>Upserts identities and group memberships pushed by external directories (LDAP/AD).</summary>
public sealed class DirectorySyncService(IDirectoryDbContextAbstractions db, UserService users, LicenseGuardServices license, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<DirectorySyncResultContracts> SyncAsync(DirectorySyncBatchContracts batch, CancellationToken ct)
    {
        int created = 0, updated = 0, disabled = 0, deprovisioned = 0, skipped = 0;
        var warnings = new List<string>();
        var ids = new Dictionary<string, Guid>(StringComparer.Ordinal);

        var existing = await db.Users.Where(u => u.SourceConnectorId == batch.ConnectorId).ToListAsync(ct);
        var byUniqueId = existing.Where(u => u.ExternalId is not null).ToDictionary(u => u.ExternalId!, StringComparer.Ordinal);

        foreach (var r in batch.Records)
        {
            try
            {
                if (!byUniqueId.TryGetValue(r.UniqueId, out var user))
                {
                    if (r.Disabled || !batch.AllowCreate) { skipped++; continue; }
                    await license.EnsureCanActivateAsync(ct);
                    user = await users.CreateAsync(new CreateUserRequestContracts(
                        r.Email ?? r.Username, r.Username, r.DisplayName, r.GivenName, r.FamilyName, r.Department, r.JobTitle,
                        IdentitySourceDomain.Ldap, batch.ConnectorId, r.UniqueId, EmailConfirmed: r.Email is not null), ct);
                    byUniqueId[r.UniqueId] = user;
                    created++;
                }
                else
                {
                    var (fromDept, fromTitle) = (user.Department, user.JobTitle);
                    if (Apply(user, r))
                    {
                        updated++;
                        if (fromDept != user.Department || fromTitle != user.JobTitle) users.RecordMove(user, fromDept, fromTitle);
                    }
                    if (r.Disabled && user.Status == UserStatusDomain.Active)
                    {
                        await users.SuspendAsync(user, $"disabled in directory '{batch.ConnectorName}'", ct);
                        disabled++;
                    }
                    else if (!r.Disabled && user.Status is UserStatusDomain.Suspended or UserStatusDomain.Deprovisioned && !user.Pseudonymized)
                    {
                        await users.ReactivateAsync(user, ct);
                    }
                }

                ids[r.UniqueId] = user.Id;
                if (batch.SyncGroups) await SyncGroupsAsync(batch, user, r, ct);
                await db.SaveChangesAsync(ct);
            }
            catch (NexidExceptionDomain ex) when (ex is PlanLimitExceptionDomain or ConflictExceptionDomain or DomainValidationExceptionDomain)
            {
                skipped++;
                warnings.Add($"{r.Username}: {ex.Message}");
                db.ChangeTracker.Clear();
                existing = await db.Users.Where(u => u.SourceConnectorId == batch.ConnectorId).ToListAsync(ct);
                byUniqueId = existing.Where(u => u.ExternalId is not null).ToDictionary(u => u.ExternalId!, StringComparer.Ordinal);
            }
        }

        if (batch.FullSync && batch.DeprovisionMissing)
        {
            var seen = batch.Records.Select(r => r.UniqueId).ToHashSet(StringComparer.Ordinal);
            foreach (var leaver in byUniqueId.Values.Where(u => !seen.Contains(u.ExternalId!) && u.Status != UserStatusDomain.Deprovisioned).ToList())
            {
                await users.DeprovisionAsync(leaver, $"removed from directory '{batch.ConnectorName}'", ct);
                deprovisioned++;
            }
        }

        if (batch.FullSync)
        {
            await audit.RecordAsync(new AuditEntryAuditing("directory.sync.applied")
            {
                ActorType = "service", TargetType = "ldap_connector", TargetId = batch.ConnectorId.ToString(),
                Data = new { seen = batch.Records.Count, created, updated, disabled, deprovisioned, skipped },
            }, ct);
        }
        return new DirectorySyncResultContracts(batch.Records.Count, created, updated, disabled, deprovisioned, skipped, warnings, ids);
    }

    private static bool Apply(User user, DirectorySyncRecordContracts r)
    {
        var changed = false;
        void Set(Func<string?> get, Action<string?> set, string? value)
        {
            if (string.Equals(get(), value, StringComparison.Ordinal)) return;
            set(value);
            changed = true;
        }
        Set(() => user.UserName, v => { user.UserName = v!; user.NormalizedUserName = User.Normalize(v!); }, r.Username);
        Set(() => user.Email, v => { user.Email = v; user.NormalizedEmail = v is null ? null : User.Normalize(v); user.EmailConfirmed = v is not null; }, r.Email);
        Set(() => user.DisplayName, v => user.DisplayName = v, r.DisplayName);
        Set(() => user.GivenName, v => user.GivenName = v, r.GivenName);
        Set(() => user.FamilyName, v => user.FamilyName = v, r.FamilyName);
        Set(() => user.Department, v => user.Department = v, r.Department);
        Set(() => user.JobTitle, v => user.JobTitle = v, r.JobTitle);
        return changed;
    }

    private async Task SyncGroupsAsync(DirectorySyncBatchContracts batch, User user, DirectorySyncRecordContracts record, CancellationToken ct)
    {
        var desiredDns = record.GroupDns.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var groups = await db.Groups.Where(g => g.SourceConnectorId == batch.ConnectorId).ToListAsync(ct);
        var byDn = groups.Where(g => g.ExternalId is not null).ToDictionary(g => g.ExternalId!, StringComparer.OrdinalIgnoreCase);
        foreach (var g in db.Groups.Local.Where(g => g.SourceConnectorId == batch.ConnectorId && g.ExternalId is not null && !byDn.ContainsKey(g.ExternalId)))
            byDn[g.ExternalId!] = g;

        foreach (var dn in desiredDns.Where(dn => !byDn.ContainsKey(dn)))
        {
            var name = DistinguishedNameServices.CommonName(dn);
            if (await db.Groups.AnyAsync(g => g.Name == name, ct) || db.Groups.Local.Any(g => g.Name == name)) name = $"{name} ({batch.ConnectorName})";
            var group = new Group
            {
                Name = name, Source = IdentitySourceDomain.Ldap, SourceConnectorId = batch.ConnectorId, ExternalId = dn,
                Description = $"Synchronised from {batch.ConnectorName}", CreatedAt = time.GetUtcNow(),
            };
            db.Groups.Add(group);
            byDn[dn] = group;
        }

        var directoryGroupIds = byDn.Values.Select(g => g.Id).ToHashSet();
        var current = await db.GroupMemberships.Where(m => m.UserId == user.Id && directoryGroupIds.Contains(m.GroupId)).ToListAsync(ct);
        var desiredIds = desiredDns.Select(dn => byDn[dn].Id).ToHashSet();
        db.GroupMemberships.RemoveRange(current.Where(m => !desiredIds.Contains(m.GroupId)));
        foreach (var id in desiredIds.Where(id => current.All(m => m.GroupId != id)))
            db.GroupMemberships.Add(new GroupMembership { GroupId = id, UserId = user.Id, Source = AssignmentSourceDomain.Directory });
    }
}
