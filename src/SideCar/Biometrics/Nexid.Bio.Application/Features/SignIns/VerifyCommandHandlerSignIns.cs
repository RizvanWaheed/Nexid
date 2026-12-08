using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Features.Verifications;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Features.SignIns;

/// <summary>
/// Handles <see cref="VerifyCommandSignIns"/>. Issues a first-stage assertion with this modality's amr; the session service
/// then asks for a second factor of another kind when the user has one. Every failure answers the same way.
/// </summary>
public sealed class VerifyCommandHandlerSignIns(ITenantContextTenancy tc, CurrentModalityService modality, IBiometricEngineAbstractions engine,
    SignInPolicyService policies, SignInSupportService support, IDirectoryClientClientContracts directory, IDispatcherCqrs dispatcher,
    IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<VerifyCommandSignIns, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(VerifyCommandSignIns command, CancellationToken ct)
    {
        var tenant = tc.Require();
        var policy = await policies.GetAsync(ct);
        if (!policy.Verify || !policy.Modalities.Contains(modality.Route.Slug))
            return OutcomeCqrs.Problem(403, "biometric_not_allowed", "Biometric sign-in is not available here.");
        if (!engine.IsAvailable) return OutcomeCqrs.Problem(503, "biometric_unavailable", "Biometric sign-in is unavailable. Try another method.");
        if (string.IsNullOrWhiteSpace(command.Login)) return OutcomeCqrs.Problem(400, "login_required", "Enter your user name or e-mail.");

        var user = await directory.LookupAsync(command.Login.Trim(), ct);
        if (user is null || user.TenantId != tenant.Id) return await support.FirstFactorFailureAsync("verify", "unknown_login", null, ct);
        if (user.Status != UserStatusDomain.Active) return await support.FirstFactorFailureAsync("verify", "account_inactive", user.Id, ct);
        if (await support.EnrolledSubjectAsync(user.Id, ct) is not Guid subjectId) return await support.FirstFactorFailureAsync("verify", "not_enrolled", user.Id, ct);

        try
        {
            var result = await dispatcher.SendAsync(new CreateCommandVerifications(subjectId, command.Capture, $"user:{user.Id}"), ct);
            if (!result.IsMatch) return await support.FirstFactorFailureAsync("verify", result.ReasonCode ?? result.Decision.ToString(), user.Id, ct);
            if (support.LivenessMissing(policy, result.Liveness)) return await support.FirstFactorFailureAsync("verify", "liveness_missing", user.Id, ct);
        }
        catch (NexidExceptionDomain ex) when (ex.StatusCode is >= 400 and < 500)
        {
            return await support.FirstFactorFailureAsync("verify", ex.Code, user.Id, ct);
        }

        await support.SignedInAsync(user.Id, ct);
        return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(user.Id, tenant.Id, modality.Route.Amr, AssertionStageSecurity.First)));
    }
}
