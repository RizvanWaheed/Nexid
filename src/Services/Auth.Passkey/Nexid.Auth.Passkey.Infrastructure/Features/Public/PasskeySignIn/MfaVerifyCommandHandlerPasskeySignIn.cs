using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>Handles <see cref="MfaVerifyCommandPasskeySignIn"/> (POST <c>/api/auth/passkey/mfa/verify</c>: Verify passkey as second factor).</summary>
public sealed class MfaVerifyCommandHandlerPasskeySignIn(WebAuthnService webauthn, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<MfaVerifyCommandPasskeySignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(MfaVerifyCommandPasskeySignIn command, CancellationToken ct)
    {
        var req = command.Req;
        try
        {
            var (flow, userId) = await webauthn.CompleteAssertionAsync(req.FlowId, req.Credential, ct);
            if (flow.PendingId is not Guid pid || flow.UserId != userId) throw new DomainValidationExceptionDomain("Challenge mismatch.");
            return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(userId, flow.TenantId, ["hwk"], AssertionStageSecurity.Second, pid)));
        }
        catch (Exception ex) when (ex is Fido2VerificationException or DomainValidationExceptionDomain)
        {
            await audit.RecordAsync(new AuditEntryAuditing("user.mfa.failed", AuditOutcomeDomain.Failure) { Data = new { method = "webauthn", reason = ex.Message } }, ct);
            return OutcomeCqrs.Problem(400, "invalid_security_key", "The security key could not be verified.");
        }
    }
}
