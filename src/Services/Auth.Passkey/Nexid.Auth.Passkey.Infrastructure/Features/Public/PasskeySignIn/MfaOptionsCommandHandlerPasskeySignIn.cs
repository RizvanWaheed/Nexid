using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>Handles <see cref="MfaOptionsCommandPasskeySignIn"/> (POST <c>/api/auth/passkey/mfa/options</c>: Get passkey options for step-up).</summary>
public sealed class MfaOptionsCommandHandlerPasskeySignIn(ITenantContextTenancy tc, IPendingTokenServiceSecurity pending, WebAuthnService webauthn) : ICommandHandlerCqrs<MfaOptionsCommandPasskeySignIn, CeremonyOptionsResponseContracts>
{
    public async Task<CeremonyOptionsResponseContracts> HandleAsync(MfaOptionsCommandPasskeySignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var p = await pending.RequireAsync(req.PendingToken, tc.TenantId);
        var (flowId, options) = await webauthn.BeginAssertionAsync(p.UserId, p.TenantId, p.PendingId, requireUserVerification: false, ct);
        return new CeremonyOptionsResponseContracts(flowId, JsonNode.Parse(options.ToJson()));
    }
}
