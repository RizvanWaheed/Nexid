using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;
using static Nexid.Directory.Application.Features.Admin.AdminUserSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="DeprovisionCommandUsers"/> (POST <c>/api/admin/users/{id:guid}/deprovision</c>: Deprovision user).</summary>
public sealed class DeprovisionCommandHandlerUsers(ICurrentUserSecurity me, IDirectoryDbContextAbstractions db, UserService users) : ICommandHandlerCqrs<DeprovisionCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeprovisionCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await users.DeprovisionAsync(await LoadOther(db, id, me, ct), input.Reason ?? "admin", ct);
        return OutcomeCqrs.NoContent();
    }
}
