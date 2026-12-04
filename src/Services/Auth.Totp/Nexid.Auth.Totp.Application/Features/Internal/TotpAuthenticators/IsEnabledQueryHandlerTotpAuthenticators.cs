using Nexid.Auth.Totp.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Internal.TotpAuthenticators;

/// <summary>Handles <see cref="IsEnabledQueryTotpAuthenticators"/> (GET <c>/internal/totp/{userId:guid}/enabled</c>: Is the authenticator app enabled).</summary>
public sealed class IsEnabledQueryHandlerTotpAuthenticators(TotpService totp) : IQueryHandlerCqrs<IsEnabledQueryTotpAuthenticators, BoolDtoContracts>
{
    public async Task<BoolDtoContracts> HandleAsync(IsEnabledQueryTotpAuthenticators query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new BoolDtoContracts((await totp.GetStatusAsync(userId, ct)).Enabled);
    }
}
