using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Features.Verifications;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Features.SignIns;

/// <summary>Handles <see cref="MfaCommandSignIns"/>. The user is known from the pending token, so capture problems are explained.</summary>
public sealed class MfaCommandHandlerSignIns(ITenantContextTenancy tc, CurrentModalityService modality, IBiometricEngineAbstractions engine,
    IPendingTokenServiceSecurity pending, SignInPolicyService policies, SignInSupportService support, IDispatcherCqrs dispatcher,
    IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<MfaCommandSignIns, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(MfaCommandSignIns command, CancellationToken ct)
    {
        var p = await pending.RequireAsync(command.PendingToken, tc.TenantId);
        var policy = await policies.GetAsync(ct);
        if (!policy.Mfa || !policy.Modalities.Contains(modality.Route.Slug))
            return OutcomeCqrs.Problem(403, "biometric_not_allowed", "This biometric cannot be used as a second factor here.");
        if (!engine.IsAvailable) return OutcomeCqrs.Problem(503, "biometric_unavailable", "This biometric is unavailable. Use another method.");
        if (await support.EnrolledSubjectAsync(p.UserId, ct) is not Guid subjectId)
            return OutcomeCqrs.Problem(400, "biometric_not_enrolled", "You have not enrolled this biometric.");

        var result = await dispatcher.SendAsync(new CreateCommandVerifications(subjectId, command.Capture, $"user:{p.UserId}"), ct);
        if (result.Decision == MatchDecisionDomain.Rejected && result.ReasonCode != ReasonCodesDomain.SubjectLockedOut)
        {
            await support.SecondFactorFailureAsync(p.UserId, result.ReasonCode ?? "rejected", ct);
            return OutcomeCqrs.Problem(422, result.ReasonCode ?? "capture_rejected", result.Reason ?? "The capture could not be used. Try again.");
        }
        if (!result.IsMatch) return await support.SecondFactorFailureAsync(p.UserId, result.ReasonCode ?? result.Decision.ToString(), ct);
        if (support.LivenessMissing(policy, result.Liveness)) return await support.SecondFactorFailureAsync(p.UserId, "liveness_missing", ct);

        await support.SignedInAsync(p.UserId, ct);
        return OutcomeCqrs.Ok(new AssertionResponseContracts(
            assertions.Issue(p.UserId, p.TenantId, modality.Route.Amr, AssertionStageSecurity.Second, p.PendingId)));
    }
}
