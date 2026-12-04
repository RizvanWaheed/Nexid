using Microsoft.EntityFrameworkCore;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="ReactivateCommandUsers"/> (POST <c>/api/admin/users/{id:guid}/reactivate</c>: Reactivate user).</summary>
public sealed class ReactivateCommandHandlerUsers(IDirectoryDbContextAbstractions db, UserService users) : ICommandHandlerCqrs<ReactivateCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ReactivateCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        await users.ReactivateAsync(await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundExceptionDomain("User"), ct);
        return OutcomeCqrs.NoContent();
    }
}
