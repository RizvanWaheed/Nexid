using Microsoft.EntityFrameworkCore;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="ConfirmEmailCommandUsers"/> (POST <c>/internal/users/{id:guid}/email-confirmed</c>: Mark e-mail as confirmed).</summary>
public sealed class ConfirmEmailCommandHandlerUsers(IDirectoryDbContextAbstractions db) : ICommandHandlerCqrs<ConfirmEmailCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ConfirmEmailCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var updated = await db.Users.Where(u => u.Id == id && u.Email != null).ExecuteUpdateAsync(s => s.SetProperty(u => u.EmailConfirmed, true), ct);
        return updated == 0 ? OutcomeCqrs.NotFound() : OutcomeCqrs.NoContent();
    }
}
