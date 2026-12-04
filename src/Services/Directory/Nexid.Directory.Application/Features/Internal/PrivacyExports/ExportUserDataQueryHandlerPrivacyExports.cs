using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db, EntitlementService entitlements) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, ct);
        return u is null ? OutcomeCqrs.NotFound() : OutcomeCqrs.Ok(new
        {
            profile = new
            {
                u.Id, u.UserName, u.Email, u.EmailConfirmed, u.PhoneNumber, u.DisplayName, u.GivenName, u.FamilyName, u.Department, u.JobTitle, u.Locale,
                status = u.Status.ToString(), source = u.Source.ToString(), u.CreatedAt, u.LastLoginAt, u.TermsAcceptedAt, u.PrivacyPolicyVersion,
            },
            entitlements = await entitlements.GetEntitlementsAsync(userId, ct),
        });
    }
}
