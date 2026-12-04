using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>Handles <see cref="SetCommandPasswords"/> (POST <c>/internal/passwords/{userId:guid}</c>: Set initial password).</summary>
public sealed class SetCommandHandlerPasswords(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordService passwords) : ICommandHandlerCqrs<SetCommandPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SetCommandPasswords command, CancellationToken ct)
    {
        var userId = command.UserId;
        var req = command.Req;
        var user = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
        await passwords.SetAsync(user, req.Password, tc.Require(), ct);
        return OutcomeCqrs.NoContent();
    }
}
