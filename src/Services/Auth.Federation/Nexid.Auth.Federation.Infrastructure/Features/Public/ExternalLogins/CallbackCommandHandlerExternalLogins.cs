using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Application.Services;
using Nexid.Auth.Federation.Infrastructure.Services;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;

/// <summary>Handles <see cref="CallbackCommandExternalLogins"/>: validates state, redeems the code, links or resolves the account and issues the first-factor assertion.</summary>
public sealed class CallbackCommandHandlerExternalLogins(ITenantContextTenancy tc, ITenantDirectoryTenancy tenants, IFederationDbContextAbstractions db, ExternalAuthService external,
    FederatedAccountService accounts, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit, TimeProvider time) : ICommandHandlerCqrs<CallbackCommandExternalLogins, string>
{
    public async Task<string> HandleAsync(CallbackCommandExternalLogins command, CancellationToken ct)
    {
        var state = command.State;
        if (state is null || state.ExpiresAt < time.GetUtcNow() || !string.Equals(state.State, command.StateParameter, StringComparison.Ordinal))
            return "/login?error=external_state";

        var tenant = await tenants.GetByIdAsync(state.TenantId, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return "/login?error=tenant";
        tc.Set(tenant);
        string Fail(string code) => $"/login?tenant={tenant.Slug}&error={code}&returnUrl={Uri.EscapeDataString(state.ReturnUrl)}";

        if (command.Error is { } idpError)
        {
            await audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure) { Data = new { method = "external", idpError } }, ct);
            return Fail("external_denied");
        }

        var provider = await db.Providers.FirstOrDefaultAsync(p => p.Id == state.ProviderId && p.Enabled, ct);
        if (provider is null) return Fail("provider_disabled");

        ExternalProfileServices profile;
        try
        {
            profile = await external.CompleteAsync(provider, state, command.Code ?? string.Empty, command.AppleUser, ct);
        }
        catch (Exception ex) when (ex is DomainValidationExceptionDomain or HttpRequestException or System.Text.Json.JsonException)
        {
            await audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure)
            {
                Data = new { method = "external", provider = provider.DisplayName, reason = ex.Message },
            }, ct);
            return Fail("external_failed");
        }

        try
        {
            if (state.Mode == "link" && state.LinkUserId is Guid linkUser)
            {
                await accounts.LinkAsync(provider, profile, linkUser, auto: false, ct);
                return "/account/security?linked=1";
            }

            var user = await accounts.ResolveAsync(provider, profile, ct);
            if (user.Status != UserStatusDomain.Active) return Fail("account_inactive");

            var assertion = assertions.Issue(user.Id, user.TenantId, ["fed", provider.IsFederation ? "enterprise" : "social"], AssertionStageSecurity.First);
            return $"/login/complete?tenant={Uri.EscapeDataString(tenant.Slug)}&returnUrl={Uri.EscapeDataString(state.ReturnUrl)}#assertion={assertion}";
        }
        catch (FederationExceptionServices ex)
        {
            return state.Mode == "link" ? $"/account/security?error={ex.Code}" : Fail(ex.Code);
        }
    }
}
