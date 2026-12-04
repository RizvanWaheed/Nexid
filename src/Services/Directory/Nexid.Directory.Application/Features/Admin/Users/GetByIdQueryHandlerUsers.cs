using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Services;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="GetByIdQueryUsers"/> (GET <c>/api/admin/users/{id:guid}</c>: Get user).</summary>
public sealed class GetByIdQueryHandlerUsers([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<GetByIdQueryUsers, UserDetailViewContracts>
{
    public async Task<UserDetailViewContracts> HandleAsync(GetByIdQueryUsers query, CancellationToken ct)
    {
        var id = query.Id;
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("User");
        var groups = await db.GroupMemberships.AsNoTracking().Where(m => m.UserId == id)
            .Select(m => new GroupMembershipViewContracts(m.GroupId, m.Group!.Name, m.Source, m.AddedAt, m.ExpiresAt)).ToListAsync(ct);
        var manager = u.ManagerId is Guid mid ? (await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == mid, ct))?.ToBrief() : null;
        return new UserDetailViewContracts(u.ToDto(), u.StatusChangedAt, u.TermsAcceptedAt, u.PrivacyPolicyVersion, manager, groups);
    }
}
