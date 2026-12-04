using Nexid.Auth.Totp.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Internal.TotpAuthenticators;

/// <summary>Handles <see cref="VerifyCommandTotpAuthenticators"/> (POST <c>/internal/totp/{userId:guid}/verify</c>: Verify a TOTP code).</summary>
public sealed class VerifyCommandHandlerTotpAuthenticators(TotpService totp) : ICommandHandlerCqrs<VerifyCommandTotpAuthenticators, BoolDtoContracts>
{
    public async Task<BoolDtoContracts> HandleAsync(VerifyCommandTotpAuthenticators command, CancellationToken ct)
    {
        var userId = command.UserId;
        var req = command.Req;
        return new BoolDtoContracts(!string.IsNullOrWhiteSpace(req.Code) && await totp.VerifyAsync(userId, req.Code.Trim(), ct));
    }
}
