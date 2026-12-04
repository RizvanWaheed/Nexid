using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>Handles <see cref="SendInvitationCommandPasswords"/> (POST <c>/internal/passwords/{userId:guid}/invitation</c>: Send invitation e-mail).</summary>
public sealed class SendInvitationCommandHandlerPasswords(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordEmailService emails) : ICommandHandlerCqrs<SendInvitationCommandPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SendInvitationCommandPasswords command, CancellationToken ct)
    {
        var userId = command.UserId;
        var user = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
        await emails.SendInvitationAsync(user, tc.Require(), ct);
        return OutcomeCqrs.NoContent();
    }
}
