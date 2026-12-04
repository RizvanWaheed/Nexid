using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin;

public static class AdminUserSupportAdmin
{
    public static async Task<User> LoadOther(IDirectoryDbContextAbstractions db, Guid id, ICurrentUserSecurity me, CancellationToken ct)
    {
        if (id == me.UserId) throw new ForbiddenExceptionDomain("You cannot perform this action on your own account.");
        return await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundExceptionDomain("User");
    }
}
