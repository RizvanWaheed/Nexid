using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Infrastructure.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;

/// <summary>Handles <see cref="StartCommandExternalLogins"/>: builds the authorization request (PKCE, state, nonce) for the provider.</summary>
public sealed class StartCommandHandlerExternalLogins(ITenantContextTenancy tc, ICurrentUserSecurity user, IFederationDbContextAbstractions db, ExternalAuthService external)
    : ICommandHandlerCqrs<StartCommandExternalLogins, ExternalLoginStartExternalLogins>
{
    public async Task<ExternalLoginStartExternalLogins> HandleAsync(StartCommandExternalLogins command, CancellationToken ct)
    {
        var tenant = tc.Require();
        var provider = await db.Providers.AsNoTracking().FirstOrDefaultAsync(p => p.Id == command.ProviderId && p.Enabled, ct)
                       ?? throw new NotFoundExceptionDomain("Identity provider");
        if (provider.IsFederation) tenant.EnsureFeature(PlanFeatureDomain.FederationConnectors);

        var linking = string.Equals(command.Mode, "link", StringComparison.Ordinal);
        if (linking && user.UserIdOrNull is null)
            return new ExternalLoginStartExternalLogins($"/login?tenant={tenant.Slug}&returnUrl=%2Faccount%2Fsecurity", null);

        var (url, state) = await external.BuildChallengeAsync(provider, ReturnUrlsSecurity.Safe(command.ReturnUrl), linking ? "link" : "login",
            linking ? user.UserIdOrNull : null, ct, linking ? null : command.LoginHint);
        return new ExternalLoginStartExternalLogins(url, state);
    }
}
