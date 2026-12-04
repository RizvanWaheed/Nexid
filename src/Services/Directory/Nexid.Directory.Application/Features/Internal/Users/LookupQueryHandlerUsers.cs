using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;
using Nexid.Directory.Domain;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="LookupQueryUsers"/> (GET <c>/internal/users/lookup</c>: Look up a user by name or e-mail).</summary>
public sealed class LookupQueryHandlerUsers([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<LookupQueryUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(LookupQueryUsers query, CancellationToken ct)
    {
        var login = query.Login;
        var normalized = User.Normalize(login);
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.NormalizedUserName == normalized, ct)
                ?? await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.NormalizedEmail == normalized, ct);
        return u is null ? OutcomeCqrs.NotFound() : OutcomeCqrs.Ok(u.ToDto());
    }
}
