using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Domain;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using static Nexid.Auth.Federation.Application.Features.Admin.AdminIdentityProviderSupportAdmin;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>Handles <see cref="CreateCommandIdentityProviders"/> (POST <c>/api/admin/identity-providers</c>: Create identity provider).</summary>
public sealed class CreateCommandHandlerIdentityProviders(ITenantContextTenancy tc, IFederationDbContextAbstractions db, ISecretProtectorSecurity secrets, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<CreateCommandIdentityProviders, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandIdentityProviders command, CancellationToken ct)
    {
        var input = command.Input;
        Validate(input, tc.Require());
        var provider = new ExternalIdentityProvider { Kind = input.Kind, DisplayName = input.DisplayName.Trim(), ClientId = input.ClientId.Trim() };
        Apply(provider, input, secrets);
        db.Providers.Add(provider);
        audit.Enqueue(new AuditEntryAuditing("admin.idp.created") { TargetType = "identity_provider", TargetId = provider.Id.ToString(), Data = new { kind = input.Kind.ToString(), provider.DisplayName } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Created($"/api/admin/identity-providers/{provider.Id}", new { provider.Id });
    }
}
