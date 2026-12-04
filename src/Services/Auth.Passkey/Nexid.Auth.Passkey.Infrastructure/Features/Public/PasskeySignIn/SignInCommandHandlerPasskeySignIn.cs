using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>Handles <see cref="SignInCommandPasskeySignIn"/> (POST <c>/api/auth/passkey/verify</c>: Sign in with a passkey).</summary>
public sealed class SignInCommandHandlerPasskeySignIn(ITenantContextTenancy tc, WebAuthnService webauthn, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<SignInCommandPasskeySignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SignInCommandPasskeySignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        try
        {
            var (flow, userId) = await webauthn.CompleteAssertionAsync(req.FlowId, req.Credential, ct);
            if (flow.TenantId != tenant.Id || flow.PendingId is not null) throw new DomainValidationExceptionDomain("Challenge mismatch.");
            return OutcomeCqrs.Ok(new AssertionResponseContracts(assertions.Issue(userId, tenant.Id, ["hwk", "mfa"], AssertionStageSecurity.Complete)));
        }
        catch (Exception ex) when (ex is Fido2VerificationException or DomainValidationExceptionDomain)
        {
            await audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure) { Data = new { method = "passkey", reason = ex.Message } }, ct);
            return OutcomeCqrs.Problem(401, "invalid_passkey", "The passkey could not be verified.");
        }
    }
}
