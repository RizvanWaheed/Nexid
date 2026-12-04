using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;

/// <summary>Handles <see cref="CreateCommandPasskeys"/> (POST <c>/api/account/passkeys</c>: Register a passkey).</summary>
public sealed class CreateCommandHandlerPasskeys(ICurrentUserSecurity user, IDirectoryClientClientContracts directory, WebAuthnService webauthn, IPendingTokenServiceSecurity pending, IAssertionIssuerSecurity assertions) : ICommandHandlerCqrs<CreateCommandPasskeys, RegisterPasskeyResponseContracts>
{
    public async Task<RegisterPasskeyResponseContracts> HandleAsync(CreateCommandPasskeys command, CancellationToken ct)
    {
        var req = command.Req;
        var profile = await directory.GetUserAsync(user.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        var credential = await webauthn.CompleteRegistrationAsync(profile, req.FlowId, req.Credential, req.Nickname, ct);
        string? assertion = null;
        if (!string.IsNullOrEmpty(req.PendingToken))
        {
            var p = await pending.RequireAsync(req.PendingToken, user.TenantId);
            if (p.UserId != user.UserId) throw new ForbiddenExceptionDomain("The pending sign-in belongs to another user.");
            assertion = assertions.Issue(p.UserId, p.TenantId, ["hwk"], AssertionStageSecurity.Second, p.PendingId);
        }
        return new RegisterPasskeyResponseContracts(credential.Id, credential.Nickname, credential.CreatedAt, assertion);
    }
}
