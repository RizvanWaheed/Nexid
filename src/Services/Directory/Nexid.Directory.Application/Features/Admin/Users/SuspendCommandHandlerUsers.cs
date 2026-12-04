using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;
using static Nexid.Directory.Application.Features.Admin.AdminUserSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="SuspendCommandUsers"/> (POST <c>/api/admin/users/{id:guid}/suspend</c>: Suspend user).</summary>
public sealed class SuspendCommandHandlerUsers(ICurrentUserSecurity me, IDirectoryDbContextAbstractions db, UserService users) : ICommandHandlerCqrs<SuspendCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SuspendCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await users.SuspendAsync(await LoadOther(db, id, me, ct), input.Reason ?? "admin", ct);
        return OutcomeCqrs.NoContent();
    }
}
