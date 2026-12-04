using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Public.Onboarding;

/// <summary>Handles <see cref="SignUpCommandOnboarding"/> (POST <c>/api/onboarding/signup</c>: Sign up a new organisation).</summary>
public sealed class SignUpCommandHandlerOnboarding(TenantProvisioningService provisioning, IOptions<NexidOptions> options) : ICommandHandlerCqrs<SignUpCommandOnboarding, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SignUpCommandOnboarding command, CancellationToken ct)
    {
        var req = command.Req;
        if (!options.Value.AllowPublicSignup) return OutcomeCqrs.Problem(403, "signup_disabled", "Public sign-up is disabled.");
        if (!req.AcceptTerms) return OutcomeCqrs.Problem(400, "terms_required", "You must accept the terms of service.");
        if (string.IsNullOrWhiteSpace(req.Password)) return OutcomeCqrs.Problem(400, "password_required", "A password is required.");

        var result = await provisioning.ProvisionAsync(new ProvisioningRequestServices(
            req.OrganisationName, req.Slug, SubscriptionPlanDomain.Free, null, req.Email, req.Password, req.DisplayName, AdminEmailConfirmed: false), "anonymous", ct);
        var t = result.Tenant;
        return OutcomeCqrs.Ok(new SignupResponseContracts(new SignupTenantViewContracts(t.Id, t.Slug, t.Name, t.Plan), result.ReferenceApp.ClientId,
            $"/login?tenant={t.Slug}&returnUrl=%2Fadmin"));
    }
}
