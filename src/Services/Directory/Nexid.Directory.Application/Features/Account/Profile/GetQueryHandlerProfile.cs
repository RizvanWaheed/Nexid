using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Features.Account.Profile;

/// <summary>Handles <see cref="GetQueryProfile"/> (GET <c>/api/account/me</c>: Get my profile).</summary>
public sealed class GetQueryHandlerProfile(ICurrentUserSecurity user, ITenantContextTenancy tc, [FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db, ITenantClientClientContracts tenants) : IQueryHandlerCqrs<GetQueryProfile, MeResponseContracts>
{
    public async Task<MeResponseContracts> HandleAsync(GetQueryProfile query, CancellationToken ct)
    {
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == user.UserId, ct) ?? throw new UnauthorizedExceptionDomain("Account not found.");
        var tenant = tc.Require();
        var home = user.HomeTenantId is Guid h && h != tenant.Id ? await tenants.GetByIdAsync(h, ct) ?? tenant : tenant;
        var children = await tenants.GetChildrenAsync(home.Id, ct);
        return new MeResponseContracts(u.Id, u.UserName, u.Email, u.EmailConfirmed, u.PhoneNumber, u.ResolveDisplayName(), u.GivenName, u.FamilyName, u.Locale,
            u.Department, u.JobTitle, u.Source, u.AdminRole, u.CreatedAt, u.LastLoginAt, user.Amr,
            new MeTenantViewContracts(home.Id, home.Slug, home.Name, home.Plan, home.Branding, children, home.Languages.Normalized()));
    }
}
