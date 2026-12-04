using Microsoft.EntityFrameworkCore;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Application.Features.Admin;

/// <summary>Protocol-neutral application administration. Protocol settings: /api/admin/apps/{id}/{oauth|saml|wsfed|radius|ldap}.</summary>
public static class AdminApplicationSupportAdmin
{
    public static async Task<RegisteredApp> Load(IAppRegistryDbContextAbstractions db, Guid id, CancellationToken ct, bool tracking = true) =>
        await (tracking ? db.Apps : db.Apps.AsNoTracking()).FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundExceptionDomain("Application");
}
