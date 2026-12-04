using Microsoft.EntityFrameworkCore;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Domain;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Application.Services;

/// <summary>
/// Policy decision point for every protocol: login method allow-list, account status, MFA (policy, group, client-requested),
/// assignment, and claim release. Protocol services are enforcement points only.
/// </summary>
public sealed class PolicyDecisionPointServices(IAppRegistryDbContextAbstractions db, IDirectoryClientClientContracts directory, ITenantContextTenancy tenantContext)
{
    public async Task<AppPolicyDecisionContracts> DecideAsync(Guid applicationId, AppPolicyRequestContracts request, CancellationToken ct)
    {
        var app = await db.Apps.AsNoTracking().FirstOrDefaultAsync(a => a.Id == applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        var info = app.ToInfo();
        if (!app.IsReady) return Decision(PolicyOutcomesContracts.Denied, "app_disabled", info);
        if (!LoginMethodPolicy.IsAllowed(request.Amr, app.AllowedLoginMethods)) return Decision(PolicyOutcomesContracts.LoginRequired, "login_method_not_allowed", info);

        var data = await directory.GetClaimsDataAsync(request.UserId, app.Id, ct);
        if (data is not { User.Status: UserStatusDomain.Active }) return Decision(PolicyOutcomesContracts.Denied, "account_inactive", info);
        if (!request.Amr.Contains("mfa") && app.RequiresMfa(data.GroupIds, request.MfaRequestedByClient))
            return Decision(PolicyOutcomesContracts.MfaRequired, "mfa_required", info, data);
        if (app.RequireAssignment && data.Roles.Count == 0) return Decision(PolicyOutcomesContracts.Denied, "not_assigned", info, data);

        var claims = ClaimResolverServices.Resolve(data, tenantContext.Require(), app, request.Scopes);
        return new AppPolicyDecisionContracts(PolicyOutcomesContracts.Allow, null, info, data.User, claims, data.Roles, data.GroupNames);
    }

    private static AppPolicyDecisionContracts Decision(string outcome, string reason, ApplicationInfoDtoContracts app, ClaimsDataDtoContracts? data = null) =>
        new(outcome, reason, app, data?.User, [], data?.Roles ?? [], data?.GroupNames ?? []);
}
