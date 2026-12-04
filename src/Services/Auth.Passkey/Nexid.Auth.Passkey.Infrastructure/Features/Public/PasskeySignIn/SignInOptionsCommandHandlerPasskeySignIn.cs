using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>Handles <see cref="SignInOptionsCommandPasskeySignIn"/> (POST <c>/api/auth/passkey/options</c>: Get passkey sign-in options).</summary>
public sealed class SignInOptionsCommandHandlerPasskeySignIn(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, WebAuthnService webauthn) : ICommandHandlerCqrs<SignInOptionsCommandPasskeySignIn, CeremonyOptionsResponseContracts>
{
    public async Task<CeremonyOptionsResponseContracts> HandleAsync(SignInOptionsCommandPasskeySignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        Guid? userId = null;
        if (!string.IsNullOrWhiteSpace(req.Username)) userId = (await directory.LookupAsync(req.Username.Trim(), ct))?.Id;
        // Unknown users receive a usernameless challenge, so the response does not reveal whether an account exists.
        var (flowId, options) = await webauthn.BeginAssertionAsync(userId, tenant.Id, null, requireUserVerification: true, ct);
        return new CeremonyOptionsResponseContracts(flowId, JsonNode.Parse(options.ToJson()));
    }
}
