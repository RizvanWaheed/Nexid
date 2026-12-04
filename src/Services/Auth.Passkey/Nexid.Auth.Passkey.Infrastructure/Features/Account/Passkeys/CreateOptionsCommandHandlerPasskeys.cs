using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;

/// <summary>Handles <see cref="CreateOptionsCommandPasskeys"/> (POST <c>/api/account/passkeys/options</c>: Get passkey registration options).</summary>
public sealed class CreateOptionsCommandHandlerPasskeys(ICurrentUserSecurity user, IDirectoryClientClientContracts directory, WebAuthnService webauthn) : ICommandHandlerCqrs<CreateOptionsCommandPasskeys, CeremonyOptionsResponseContracts>
{
    public async Task<CeremonyOptionsResponseContracts> HandleAsync(CreateOptionsCommandPasskeys command, CancellationToken ct)
    {
        var profile = await directory.GetUserAsync(user.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        var (flowId, options) = await webauthn.BeginRegistrationAsync(profile, ct);
        return new CeremonyOptionsResponseContracts(flowId, JsonNode.Parse(options.ToJson()));
    }
}
