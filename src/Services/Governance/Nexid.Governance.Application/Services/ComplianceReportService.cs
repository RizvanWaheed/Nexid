using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Governance.Application.Abstractions;

namespace Nexid.Governance.Application.Services;

/// <summary>Compliance reporting composed from the services that own each fact (API composition).</summary>
public sealed class ComplianceReportService(IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory, ISessionClientClientContracts sessions, IAppRegistryClientClientContracts identity,
    IAuditClientClientContracts audit, IPrivacyClientClientContracts privacy, TimeProvider time)
{
    public async Task<ComplianceSummaryServices> GetSummaryAsync(CancellationToken ct = default)
    {
        var now = time.GetUtcNow();
        var cutoff = now.AddDays(-90);

        var usersTask = directory.GetUserReportAsync(ct);
        var mfaTask = sessions.GetUsersWithMfaAsync(ct);
        var passkeyTask = sessions.GetUsersWithFactorAsync("webauthn", ct);
        var sessionsTask = sessions.CountActiveSessionsAsync(ct);
        var appsTask = identity.GetApplicationCountsAsync(ct);
        var mfaAppsTask = identity.GetMfaApplicationCountAsync(ct);
        var auditTask = audit.GetCountsAsync(ct);
        var privacyTask = privacy.GetCountsAsync(ct);
        await Task.WhenAll(usersTask, mfaTask, passkeyTask, sessionsTask, appsTask, mfaAppsTask, auditTask, privacyTask);

        var users = await usersTask;
        var mfaUsers = (await mfaTask).ToHashSet();
        var active = users.Where(u => u.Status == UserStatusDomain.Active).ToList();
        var mfa = active.Count(u => mfaUsers.Contains(u.Id));
        var pending = await db.AccessRequests.CountAsync(r => r.Status == AccessRequestStatusDomain.Pending, ct);
        var reviews = await db.Campaigns.CountAsync(c => c.Status == ReviewCampaignStatusDomain.Open, ct);
        var auditCounts = await auditTask;
        var dsar = await privacyTask;

        return new ComplianceSummaryServices(
            users.Count,
            active.Count,
            users.Count(u => u.Status == UserStatusDomain.Suspended),
            users.Count(u => u.Status == UserStatusDomain.Deprovisioned),
            mfa,
            active.Count == 0 ? 100 : Math.Round(mfa * 100.0 / active.Count, 1),
            (await passkeyTask).Count,
            active.Count(u => u.AdminRole != AdminRoleDomain.None),
            active.Count(u => (u.LastLoginAt ?? u.CreatedAt) < cutoff),
            await sessionsTask,
            (await appsTask).Value,
            (await mfaAppsTask).Value,
            pending,
            reviews,
            dsar.Open,
            dsar.Overdue,
            auditCounts.FailedWebhookDeliveries,
            auditCounts.FailedLogins24h);
    }

    public async Task<List<UserComplianceRowServices>> GetUsersWithoutMfaAsync(CancellationToken ct = default)
    {
        var mfa = (await sessions.GetUsersWithMfaAsync(ct)).ToHashSet();
        return await UsersAsync(u => u.Status == UserStatusDomain.Active && !mfa.Contains(u.Id), mfa, ct);
    }

    public async Task<List<UserComplianceRowServices>> GetInactiveUsersAsync(int days, CancellationToken ct = default)
    {
        var cutoff = time.GetUtcNow().AddDays(-Math.Clamp(days, 1, 3650));
        var mfa = (await sessions.GetUsersWithMfaAsync(ct)).ToHashSet();
        return await UsersAsync(u => u.Status == UserStatusDomain.Active && (u.LastLoginAt ?? u.CreatedAt) < cutoff, mfa, ct);
    }

    public async Task<List<UserComplianceRowServices>> GetPrivilegedUsersAsync(CancellationToken ct = default)
    {
        var mfa = (await sessions.GetUsersWithMfaAsync(ct)).ToHashSet();
        return await UsersAsync(u => u.AdminRole != AdminRoleDomain.None, mfa, ct);
    }

    public async Task<List<EntitlementReportRowContracts>> GetEntitlementsAsync(CancellationToken ct = default) =>
        [.. (await directory.GetEntitlementReportAsync(ct)).OrderBy(r => r.UserName).ThenBy(r => r.Application).ThenBy(r => r.Role)];

    private async Task<List<UserComplianceRowServices>> UsersAsync(Func<UserReportRowContracts, bool> predicate, HashSet<Guid> mfa, CancellationToken ct) =>
        (await directory.GetUserReportAsync(ct)).Where(predicate).OrderBy(u => u.UserName).Take(10_000)
            .Select(u => new UserComplianceRowServices(u.Id, u.UserName, u.Email, u.DisplayName, u.Status, u.Source, u.AdminRole, mfa.Contains(u.Id), u.LastLoginAt, u.CreatedAt))
            .ToList();
}
