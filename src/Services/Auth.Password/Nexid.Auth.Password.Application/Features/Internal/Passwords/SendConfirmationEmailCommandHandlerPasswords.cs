using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>Handles <see cref="SendConfirmationEmailCommandPasswords"/> (POST <c>/internal/passwords/{userId:guid}/confirmation-email</c>: Send confirmation e-mail).</summary>
public sealed class SendConfirmationEmailCommandHandlerPasswords(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordEmailService emails) : ICommandHandlerCqrs<SendConfirmationEmailCommandPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SendConfirmationEmailCommandPasswords command, CancellationToken ct)
    {
        var userId = command.UserId;
        var user = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
        await emails.SendConfirmationAsync(user, tc.Require(), ct);
        return OutcomeCqrs.NoContent();
    }
}
