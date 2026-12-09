using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Features.Identifications;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Features.SignIns;

/// <summary>
/// Handles <see cref="IdentifyCommandSignIns"/>. Only subjects linked to users count; the best user must beat the
/// runner-up by the organisation's margin. Anything else is the uniform first-factor failure.
/// </summary>
public sealed class IdentifyCommandHandlerSignIns(ITenantContextTenancy tc, CurrentModalityService modality, IBiometricEngineAbstractions engine,
    SignInPolicyService policies, SignInSupportService support, IDirectoryClientClientContracts directory, IDispatcherCqrs dispatcher,
    IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<IdentifyCommandSignIns, OutcomeCqrs>
{
    private const int Candidates = 5;

    public async Task<OutcomeCqrs> HandleAsync(IdentifyCommandSignIns command, CancellationToken ct)
    {
        var tenant = tc.Require();
        var policy = await policies.GetAsync(ct);
        var slug = modality.Route.Slug;
        if (!policy.Identify || !policy.Modalities.Contains(slug) || !policy.IdentifyModalities.Contains(slug))
            return OutcomeCqrs.Problem(403, "biometric_not_allowed", "Sign-in without a user name is not available here.");
        if (!engine.IsAvailable) return OutcomeCqrs.Problem(503, "biometric_unavailable", "Biometric sign-in is unavailable. Try another method.");

        Guid userId;
        try
        {
            var result = await dispatcher.SendAsync(new CreateCommandIdentifications(command.Capture, Candidates, $"service:{modality.Route.ServiceName}"), ct);
            if (result.Decision != MatchDecisionDomain.Match) return await support.FirstFactorFailureAsync("identify", result.ReasonCode ?? result.Decision.ToString(), null, ct);
            if (support.LivenessMissing(policy, result.Liveness)) return await support.FirstFactorFailureAsync("identify", "liveness_missing", null, ct);
            var (chosen, failure) = IdentifyDecisionSignIns.Decide(result.Candidates, policy.IdentifyMargin);
            if (chosen is not Guid id) return await support.FirstFactorFailureAsync("identify", failure!, null, ct);
            userId = id;
        }
        catch (NexidExceptionDomain ex) when (ex.StatusCode is >= 400 and < 500)
        {
            return await support.FirstFactorFailureAsync("identify", ex.Code, null, ct);
        }

        var user = await directory.GetUserAsync(userId, ct);
        if (user is null || user.TenantId != tenant.Id || user.Status != UserStatusDomain.Active)
            return await support.FirstFactorFailureAsync("identify", "account_unusable", userId, ct);

        await support.SignedInAsync(userId, ct);
        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(userId, tenant.Id, modality.Route.Amr, AssertionStageSecurity.First)));
    }
}
